-- Enables CDC on the BankingDb database and the tables Debezium captures.
-- Run AFTER EF Core migrations created the tables (scripts/setup.ps1 does this).
USE BankingDb;

IF (SELECT is_cdc_enabled FROM sys.databases WHERE name = 'BankingDb') = 0
BEGIN
    EXEC sys.sp_cdc_enable_db;
    PRINT 'CDC enabled on database BankingDb.';
END

IF NOT EXISTS (SELECT 1 FROM cdc.change_tables WHERE source_object_id = OBJECT_ID('dbo.Accounts'))
BEGIN
    EXEC sys.sp_cdc_enable_table
        @source_schema = 'dbo',
        @source_name = 'Accounts',
        @role_name = NULL,
        @supports_net_changes = 0;
    PRINT 'CDC enabled on dbo.Accounts.';
END

IF NOT EXISTS (SELECT 1 FROM cdc.change_tables WHERE source_object_id = OBJECT_ID('dbo.Transactions'))
BEGIN
    EXEC sys.sp_cdc_enable_table
        @source_schema = 'dbo',
        @source_name = 'Transactions',
        @role_name = NULL,
        @supports_net_changes = 0;
    PRINT 'CDC enabled on dbo.Transactions.';
END
GO
