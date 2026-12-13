#!/usr/bin/env python3
"""One-off: turns the Umbraco 19 uSync files into a set Umbraco 17 can import.

It was run once on dev/v17 to make template/CleanBean.Site/uSync/v17 from
uSync/v19, and is kept as the record of what was mapped. The result was then
imported into a 17 site and exported again, so the files in the repository are
uSync 17's own output, not this script's.

What it maps (see section 6 of plans/clean-bean-starter-kit-plan.md):
- The editors 19 split out go back to the ones 17 has: UrlPicker.Single to
  MultiUrlPicker, DropDown.Single to DropDown.Flexible, MediaPicker.Single to
  MediaPicker3, typed Label.* to Label.
- Menu items stop being Library elements and become content nodes in a
  "Menu Items" folder under Home, with the same keys. The Element Picker
  becomes a Multi-Node Tree Picker.
- The one reusable Library block (a call to action used on two pages) is
  copied into each page as an ordinary block.

Usage: convert-usync-19-to-17.py <uSync/v19 folder> <uSync/v17 folder> <stock 17 uSync folder>
The stock folder is a uSync export from a brand new Umbraco 17 site.
"""
import glob, json, os, re, shutil, sys, uuid

SRC, DST, STOCK = sys.argv[1:4]

MENU_ITEMS_TYPE_KEY = "3f0f6f0e-7a55-4c2b-9d0e-1a6b7c8d9e17"
MENU_ITEMS_NODE_KEY = "7c1d2e3f-4a5b-4c6d-8e9f-0a1b2c3d4e17"
HOME_KEY = "f4b47178-c657-4d54-9eb7-be5351a03add"
MENU_ITEM_TYPE_KEY = "c9970a02-80c0-46e4-bc32-a2777dd404e6"

EDITORS = {  # 19 alias: (17 alias, 17 UI alias, config to merge in)
    "Umbraco.DropDown.Single": ("Umbraco.DropDown.Flexible", "Umb.PropertyEditorUi.Dropdown", {"multiple": False}),
    "Umbraco.MediaPicker.Single": ("Umbraco.MediaPicker3", "Umb.PropertyEditorUi.MediaPicker", {"multiple": False}),
    "Umbraco.UrlPicker.Single": ("Umbraco.MultiUrlPicker", "Umb.PropertyEditorUi.MultiUrlPicker", {"minNumber": 0, "maxNumber": 1}),
    "Umbraco.Label.BigInt": ("Umbraco.Label", "Umb.PropertyEditorUi.Label", {"umbracoDataValueType": "BIGINT"}),
    "Umbraco.Label.Integer": ("Umbraco.Label", "Umb.PropertyEditorUi.Label", {"umbracoDataValueType": "INT"}),
    "Umbraco.Label.Decimal": ("Umbraco.Label", "Umb.PropertyEditorUi.Label", {"umbracoDataValueType": "DECIMAL"}),
    "Umbraco.Label.DateTime": ("Umbraco.Label", "Umb.PropertyEditorUi.Label", {"umbracoDataValueType": "DATETIME"}),
    "Umbraco.Label.Time": ("Umbraco.Label", "Umb.PropertyEditorUi.Label", {"umbracoDataValueType": "TIME"}),
    "Umbraco.ElementPicker": ("Umbraco.MultiNodeTreePicker", "Umb.PropertyEditorUi.ContentPicker", None),
}
MENU_PICKER_CONFIG = {
    "startNode": {"type": "content", "id": MENU_ITEMS_NODE_KEY},
    "filter": MENU_ITEM_TYPE_KEY,
    "minNumber": 0,
    "maxNumber": 0,
    "ignoreUserStartNodes": False,
}

def read(path):
    with open(path, encoding="utf-8-sig") as f:
        return f.read()

def write(path, text):
    os.makedirs(os.path.dirname(path), exist_ok=True)
    with open(path, "w", encoding="utf-8-sig") as f:
        f.write(text)

def key_of(text):
    m = re.search(r'<\w+ Key="([^"]+)"', text)
    return m.group(1) if m else None

stock_data_types = {key_of(read(p)): read(p) for p in glob.glob(os.path.join(STOCK, "DataTypes", "*.config"))}

if os.path.exists(DST):
    shutil.rmtree(DST)
os.makedirs(DST)

# ---- The Library: menu items, the reusable block, and what is dropped ----
menu_items = {}      # key -> file text
reusable = {}        # key -> (content type alias, {property alias: value})
for path in sorted(glob.glob(os.path.join(SRC, "Element", "*.config"))):
    text = read(path)
    if "<Empty " in text or "<ElementContainer " in text:
        continue  # delete and rename markers, and Library folders
    key = key_of(text)
    type_alias = re.search(r"<ContentType>([^<]+)</ContentType>", text).group(1)
    if type_alias == "menuItem":
        menu_items[key] = (os.path.basename(path), text)
    else:
        props = {}
        body = text[text.index("<Properties>"):text.index("</Properties>")]
        for alias, value in re.findall(r"<(\w+)>\s*<Value><!\[CDATA\[(.*?)\]\]></Value>\s*</\1>", body, re.S):
            try:
                props[alias] = json.loads(value)
            except ValueError:
                props[alias] = value
        reusable[key] = (type_alias, props)

type_keys = {}  # content type alias -> key
for path in glob.glob(os.path.join(SRC, "ContentTypes", "*.config")):
    m = re.search(r'<ContentType Key="([^"]+)" Alias="([^"]+)"', read(path))
    type_keys[m.group(2)] = m.group(1)

def udi(key):
    return "umb://document/" + key.replace("-", "")

def fix_block_json(node, page_key):
    """Walks a block editor value. Returns True if anything changed."""
    changed = False
    if isinstance(node, dict):
        # A picked list of menu items: keys become the UDI string the tree picker stores.
        value = node.get("value")
        if "alias" in node and isinstance(value, list) and value and all(isinstance(v, str) and v in menu_items for v in value):
            node["value"] = ",".join(udi(v) for v in value)
            changed = True
        # A grid of blocks: copy each Library block in as a block of the page's own.
        if "layout" in node and "contentData" in node:
            for item in walk_layout(node["layout"]):
                if item.get("isExternalContent") and item.get("contentKey") in reusable:
                    type_alias, props = reusable[item["contentKey"]]
                    new_key = str(uuid.uuid5(uuid.UUID(page_key), item["contentKey"] + item.get("key", "")))
                    node["contentData"].append({
                        "contentTypeKey": type_keys[type_alias],
                        "key": new_key,
                        "values": [{"alias": a, "culture": None, "editorAlias": None, "segment": None, "value": v} for a, v in props.items() if v not in ("", None)],
                    })
                    node.setdefault("expose", []).append({"contentKey": new_key, "culture": None, "segment": None})
                    item["contentKey"] = new_key
                if "isExternalContent" in item:
                    del item["isExternalContent"]
                    changed = True
        for child in list(node.values()):
            changed |= fix_block_json(child, page_key)
    elif isinstance(node, list):
        for child in node:
            changed |= fix_block_json(child, page_key)
    return changed

def walk_layout(layout):
    stack = [layout]
    while stack:
        current = stack.pop()
        if isinstance(current, dict):
            if "contentKey" in current:
                yield current
            stack.extend(current.values())
        elif isinstance(current, list):
            stack.extend(current)

def fix_values(text):
    page_key = key_of(text)
    def replace(match):
        raw = match.group(1)
        if not raw.lstrip().startswith(("{", "[")):
            return match.group(0)
        try:
            data = json.loads(raw)
        except ValueError:
            return match.group(0)
        if fix_block_json(data, page_key):
            return "<![CDATA[" + json.dumps(data, indent=2, ensure_ascii=False) + "]]>"
        return match.group(0)
    return re.sub(r"<!\[CDATA\[(.*?)\]\]>", replace, text, flags=re.S)

def map_editor_aliases(text):
    for old, (new, _, _) in EDITORS.items():
        text = text.replace(f"<Type>{old}</Type>", f"<Type>{new}</Type>")
    return text

# ---- Copy every folder but Element, mapping as we go ----
for folder in sorted(os.listdir(SRC)):
    src_folder = os.path.join(SRC, folder)
    if not os.path.isdir(src_folder) or folder == "Element":
        continue
    for path in sorted(glob.glob(os.path.join(src_folder, "**", "*"), recursive=True)):
        if os.path.isdir(path):
            continue
        target = os.path.join(DST, os.path.relpath(path, SRC))
        if not path.endswith(".config"):
            os.makedirs(os.path.dirname(target), exist_ok=True)
            shutil.copy2(path, target)
            continue
        text = read(path)

        if folder == "DataTypes":
            alias = re.search(r"<EditorAlias>([^<]+)</EditorAlias>", text).group(1)
            if alias == "Umbraco.MediaPicker3":
                # On 19 this editor always picks several. On 17 it picks one unless told otherwise.
                current = json.loads(re.search(r"<Config><!\[CDATA\[(.*?)\]\]></Config>", text, re.S).group(1))
                current["multiple"] = True
                text = re.sub(r"<Config>.*?</Config>", lambda _: "<Config><![CDATA[" + json.dumps(current, indent=2) + "]]></Config>", text, flags=re.S)
            if alias in EDITORS:
                new_alias, ui_alias, extra = EDITORS[alias]
                stock = stock_data_types.get(key_of(text))
                if stock is not None:
                    # A data type Umbraco ships with: use 17's own definition, keep our folder.
                    config = re.search(r"<Config>.*?</Config>", stock, re.S).group(0)
                    new_alias = re.search(r"<EditorAlias>([^<]+)</EditorAlias>", stock).group(1)
                    ui_alias = re.search(r"<EditorUIAlias>([^<]+)</EditorUIAlias>", stock).group(1)
                else:
                    current = json.loads(re.search(r"<Config><!\[CDATA\[(.*?)\]\]></Config>", text, re.S).group(1))
                    current = MENU_PICKER_CONFIG if extra is None else {**current, **extra}
                    config = "<Config><![CDATA[" + json.dumps(current, indent=2) + "]]></Config>"
                text = re.sub(r"<EditorAlias>[^<]+</EditorAlias>", f"<EditorAlias>{new_alias}</EditorAlias>", text)
                text = re.sub(r"<EditorUIAlias>[^<]+</EditorUIAlias>", f"<EditorUIAlias>{ui_alias}</EditorUIAlias>", text)
                text = re.sub(r"<Config>.*?</Config>", lambda _: config, text, flags=re.S)

        if folder in ("ContentTypes", "MediaTypes", "MemberTypes"):
            text = map_editor_aliases(text)
            text = re.sub(r"\n\s*<AllowedInLibrary>[^<]*</AllowedInLibrary>", "", text)
            if 'Alias="menuItem"' in text:
                text = text.replace("<IsElement>true</IsElement>", "<IsElement>false</IsElement>")
                text = text.replace("<Folder>Elements</Folder>", "<Folder>Data</Folder>")
                text = re.sub(r"<Description>.*?</Description>", "<Description>A single menu item (name, price, dietary tag). A node in the Menu Items folder, so it can be picked from the Menu page and the usual order form.</Description>", text, count=1, flags=re.S)
            if 'Alias="homePage"' in text:
                count = len(re.findall(r"<ContentType Key=", text[text.index("<Structure>"):text.index("</Structure>")]))
                text = text.replace("  </Structure>", f'    <ContentType Key="{MENU_ITEMS_TYPE_KEY}" SortOrder="{count}">menuItems</ContentType>\n  </Structure>')

        if folder == "Content":
            text = fix_values(text)

        write(target, text)

# ---- The Menu Items folder: its document type, its node, and the 74 item nodes ----
template = read(os.path.join(SRC, "ContentTypes", "menuitem.config"))
folder_type = template[:template.index("<Structure />")]
folder_type = folder_type.replace(MENU_ITEM_TYPE_KEY, MENU_ITEMS_TYPE_KEY).replace('Alias="menuItem"', 'Alias="menuItems"')
folder_type = folder_type.replace("<Name>Menu Item</Name>", "<Name>Menu Items</Name>").replace("<Icon>icon-coffee</Icon>", "<Icon>icon-folder</Icon>")
folder_type = re.sub(r"<Description>.*?</Description>", "<Description>The folder that holds every menu item. It has no page of its own.</Description>", folder_type, count=1, flags=re.S)
folder_type = folder_type.replace("<IsElement>true</IsElement>", "<IsElement>false</IsElement>").replace("<Folder>Elements</Folder>", "<Folder>Data</Folder>")
folder_type = re.sub(r"\n\s*<AllowedInLibrary>[^<]*</AllowedInLibrary>", "", folder_type)
folder_type += f'<Structure>\n    <ContentType Key="{MENU_ITEM_TYPE_KEY}" SortOrder="0">menuItem</ContentType>\n  </Structure>\n  <GenericProperties />\n  <Tabs />\n</ContentType>'
write(os.path.join(DST, "ContentTypes", "menuitems.config"), folder_type)

write(os.path.join(DST, "Content", "menu-items.config"), f'''<?xml version="1.0" encoding="utf-8"?>
<Content Key="{MENU_ITEMS_NODE_KEY}" Alias="Menu Items" Level="2">
  <Info>
    <Parent Key="{HOME_KEY}">Home</Parent>
    <Path>/Home/MenuItems</Path>
    <Trashed>false</Trashed>
    <ContentType>menuItems</ContentType>
    <CreateDate>2026-12-13T12:00:00</CreateDate>
    <NodeName Default="Menu Items" />
    <SortOrder>1</SortOrder>
    <Published Default="true" />
    <Schedule />
    <Template />
  </Info>
  <Properties />
</Content>''')

for key, (name, text) in menu_items.items():
    text = text.replace("<Element ", "<Content ", 1).replace("</Element>", "</Content>").replace('Level="2"', 'Level="3"', 1)
    text = re.sub(r"<Parent Key=\"[^\"]+\">[^<]*</Parent>", f'<Parent Key="{MENU_ITEMS_NODE_KEY}">Menu Items</Parent>', text)
    text = re.sub(r"<Path>/Menu/([^<]+)</Path>", r"<Path>/Home/MenuItems/\1</Path>", text)
    text = text.replace("<Schedule />", "<Schedule />\n    <Template />", 1)
    write(os.path.join(DST, "Content", "menu-item-" + name), text)

print(f"{len(menu_items)} menu items, {len(reusable)} reusable blocks copied into pages, written to {DST}")
