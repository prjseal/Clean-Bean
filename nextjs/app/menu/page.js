import ApiDown from '@/components/ApiDown';
import { formatPrice, getDictionary, getMenu } from '@/lib/umbraco';

export const metadata = { title: 'Menu' };

function tagLabel(dietaryTag, t) {
  if (dietaryTag === 'VE') return t('Menu.Vegan', 'Vegan');
  if (dietaryTag === 'V') return t('Menu.Vegetarian', 'Vegetarian');
  return null;
}

export default async function MenuPage() {
  const [menu, { t }] = await Promise.all([getMenu(), getDictionary()]);
  const title = t('Navigation.Menu', 'Menu');

  if (menu.down) {
    return (
      <>
        <h1 data-testid="page-title">{title}</h1>
        <ApiDown />
      </>
    );
  }

  if (!menu.ok || !menu.data) {
    return (
      <>
        <h1 data-testid="page-title">{title}</h1>
        <p className="notice" data-testid="menu-empty">
          The Umbraco site has no published menu yet (the API answered {menu.status}).
        </p>
      </>
    );
  }

  const groups = menu.data.groups ?? [];

  return (
    <>
      <h1 data-testid="page-title">{title}</h1>
      {groups.map((group) => (
        <section key={group.name} className="menu-group" data-testid="menu-group">
          <h2 className="section-label" data-testid="menu-group-name">
            {group.name}
          </h2>
          {(group.categories ?? []).map((category) => (
            <section
              key={category.anchorId || category.title}
              id={category.anchorId || undefined}
              className="menu-category"
              data-testid="menu-category"
            >
              <h3 className="menu-category__title" data-testid="menu-category-title">
                {category.title}
              </h3>
              {category.note && <p className="menu-category__note">{category.note}</p>}
              <ul className="menu-rows">
                {(category.items ?? []).map((item) => {
                  const label = tagLabel(item.dietaryTag, t);
                  return (
                    <li key={item.id} className="menu-row" data-testid="menu-item">
                      <span className="menu-row__name-group">
                        <span className="menu-row__name">
                          <span data-testid="menu-item-name">{item.name}</span>
                          {item.dietaryTag && (
                            <>
                              <span className="menu-row__tag" aria-hidden="true" data-testid="menu-item-tag">
                                {item.dietaryTag}
                              </span>
                              {label && <span className="visually-hidden">, {label}</span>}
                            </>
                          )}
                        </span>
                        {item.kilocalories != null && (
                          <span className="menu-row__meta" data-testid="menu-item-kcal">
                            {item.kilocalories} {t('Menu.Kcal', 'kcal')}
                            {item.kilocalorieNote ? ' ' + item.kilocalorieNote : ''}
                          </span>
                        )}
                      </span>
                      <span className="menu-row__price" data-testid="menu-item-price">
                        {formatPrice(item.price)}
                      </span>
                    </li>
                  );
                })}
              </ul>
            </section>
          ))}
        </section>
      ))}
    </>
  );
}
