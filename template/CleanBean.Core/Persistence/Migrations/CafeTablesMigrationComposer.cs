using CleanBean.Core.Composing;
using Microsoft.Extensions.Logging;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Composing;
using Umbraco.Cms.Core.DependencyInjection;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Infrastructure.Migrations.Install;
using Umbraco.Cms.Infrastructure.Persistence;
using Umbraco.Cms.Infrastructure.Persistence.DatabaseModelDefinitions;
using Umbraco.Cms.Infrastructure.Persistence.SqlSyntax;

namespace CleanBean.Core.Persistence.Migrations;

/// <summary>
/// Creates the café's three tables on a start where they are missing.
/// </summary>
public class CafeTablesMigrationComposer : IComposer
{
    public void Compose(IUmbracoBuilder builder)
        => builder.AddNotificationAsyncHandler<UmbracoApplicationStartingNotification, CafeTablesMigrationHandler>();
}

/// <summary>
/// On the Umbraco 19 branch this is a migration plan. On Umbraco 17 a
/// migration plan can stop a new SQLite site for good: the plan runs in a
/// transaction that holds a lock while it waits to change the schema, page
/// requests hold the schema while they wait for that lock, and on 17 neither
/// wait ever times out. So here each table is made by statements that run on
/// their own, outside any transaction. A statement that has to wait holds
/// nothing while it waits, so nobody can be waiting on it.
/// See umbraco-bugs/sqlite-first-boot-deadlock-on-17.md.
/// </summary>
public class CafeTablesMigrationHandler : INotificationAsyncHandler<UmbracoApplicationStartingNotification>
{
    private const int MaxAttempts = 5;

    private readonly IUmbracoDatabaseFactory _databaseFactory;
    private readonly DatabaseSchemaCreatorFactory _schemaCreatorFactory;
    private readonly ILogger<CafeTablesMigrationHandler> _logger;

    public CafeTablesMigrationHandler(
        IUmbracoDatabaseFactory databaseFactory,
        DatabaseSchemaCreatorFactory schemaCreatorFactory,
        ILogger<CafeTablesMigrationHandler> logger)
    {
        _databaseFactory = databaseFactory;
        _schemaCreatorFactory = schemaCreatorFactory;
        _logger = logger;
    }

    public async Task HandleAsync(UmbracoApplicationStartingNotification notification, CancellationToken cancellationToken)
    {
        // Only once Umbraco itself is installed and upgraded.
        if (notification.RuntimeLevel < RuntimeLevel.Run)
        {
            return;
        }

        try
        {
            // A database of its own, not the current scope's: no transaction.
            using IUmbracoDatabase database = _databaseFactory.CreateDatabase();
            DatabaseSchemaCreator creator = _schemaCreatorFactory.Create(database);

            await CreateAsync<ContactSubmissionDto>(database, creator, ContactSubmissionDto.TableName, cancellationToken);
            await CreateAsync<OrderDto>(database, creator, OrderDto.TableName, cancellationToken);
            await CreateAsync<MessageDto>(database, creator, MessageDto.TableName, cancellationToken);
        }
        catch (Exception ex)
        {
            // Without its tables the site cannot store messages or orders, so
            // stop the start: the next start makes what is missing.
            throw new InvalidOperationException("The café tables could not be created.", ex);
        }
    }

    private async Task CreateAsync<T>(IUmbracoDatabase database, DatabaseSchemaCreator creator, string name, CancellationToken cancellationToken)
    {
        if (creator.TableExists(name))
        {
            return;
        }

        // Umbraco's own installer makes its tables with this call. Without a
        // transaction round it, each of its statements stands alone.
        ISqlSyntaxProvider syntax = database.SqlContext.SqlSyntax;
        TableDefinition definition = DefinitionFactory.GetTableDefinition(typeof(T), syntax);

        for (var attempt = 1; ; attempt++)
        {
            try
            {
                syntax.HandleCreateTable(database, definition);
                _logger.LogInformation("Created the café table '{Table}'.", name);
                return;
            }
            catch (Exception ex)
            {
                // Never leave a table without its indexes: the next attempt,
                // or the next start, would see the table and make nothing more.
                DropIfHalfMade(database, creator, syntax, name);

                if (StartupDatabase.IsLocked(ex) is false || attempt >= MaxAttempts)
                {
                    throw;
                }

                _logger.LogWarning("Creating the café table '{Table}' hit a locked database (attempt {Attempt} of {MaxAttempts}); trying again.", name, attempt, MaxAttempts);
                await Task.Delay(TimeSpan.FromSeconds(1), cancellationToken);
            }
        }
    }

    private void DropIfHalfMade(IUmbracoDatabase database, DatabaseSchemaCreator creator, ISqlSyntaxProvider syntax, string name)
    {
        try
        {
            if (creator.TableExists(name))
            {
                database.Execute($"DROP TABLE {syntax.GetQuotedTableName(name)}");
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "The half made café table '{Table}' could not be removed. Drop it by hand before the next start.", name);
        }
    }
}
