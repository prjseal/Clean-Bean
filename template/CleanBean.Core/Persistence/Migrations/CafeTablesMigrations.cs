using Umbraco.Cms.Infrastructure.Migrations;

namespace CleanBean.Core.Persistence.Migrations;

// One migration per table. Each checks TableExists first, so a step that
// half-ran (or a database restored from elsewhere) doesn't fail on a second
// attempt. New tables or columns get a new step added to the end of the plan
// in CafeTablesMigrationComposer — never edit a step that has shipped.

public class AddContactSubmissionTable : AsyncMigrationBase
{
    public AddContactSubmissionTable(IMigrationContext context) : base(context) { }

    protected override Task MigrateAsync()
    {
        if (!TableExists(ContactSubmissionDto.TableName))
        {
            Create.Table<ContactSubmissionDto>().Do();
        }

        return Task.CompletedTask;
    }
}

public class AddOrderTable : AsyncMigrationBase
{
    public AddOrderTable(IMigrationContext context) : base(context) { }

    protected override Task MigrateAsync()
    {
        if (!TableExists(OrderDto.TableName))
        {
            Create.Table<OrderDto>().Do();
        }

        return Task.CompletedTask;
    }
}

public class AddMessageTable : AsyncMigrationBase
{
    public AddMessageTable(IMigrationContext context) : base(context) { }

    protected override Task MigrateAsync()
    {
        if (!TableExists(MessageDto.TableName))
        {
            Create.Table<MessageDto>().Do();
        }

        return Task.CompletedTask;
    }
}
