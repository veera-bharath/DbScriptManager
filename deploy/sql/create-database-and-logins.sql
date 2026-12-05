/*
  One-time setup of the DbScriptManager database on SQL Server.
  Run as a sysadmin (or a login with CREATE DATABASE / ALTER ANY LOGIN), with sqlcmd variables, e.g.:

    sqlcmd -S "<server>\<instance>" -E -i create-database-and-logins.sql ^
      -v AppLogin="dsm_app" AppPassword="<strong password>" DeployLogin="dsm_deploy" DeployPassword="<strong password>"

  Creates:
    - database DbScriptManager
    - $(AppLogin):    used by the running app (IIS env var ConnectionStrings__DefaultConnection); read/write only
    - $(DeployLogin): used only while deploying, to apply migrate.sql; db_owner of this database only
  Safe to re-run: existing objects are left alone (passwords are not changed).
*/
SET NOCOUNT ON;

IF DB_ID(N'DbScriptManager') IS NULL
BEGIN
    CREATE DATABASE [DbScriptManager];
    PRINT 'Created database DbScriptManager.';
END
GO

IF SUSER_ID(N'$(AppLogin)') IS NULL
BEGIN
    CREATE LOGIN [$(AppLogin)] WITH PASSWORD = N'$(AppPassword)', DEFAULT_DATABASE = [DbScriptManager], CHECK_POLICY = ON;
    PRINT 'Created login $(AppLogin).';
END

IF SUSER_ID(N'$(DeployLogin)') IS NULL
BEGIN
    CREATE LOGIN [$(DeployLogin)] WITH PASSWORD = N'$(DeployPassword)', DEFAULT_DATABASE = [DbScriptManager], CHECK_POLICY = ON;
    PRINT 'Created login $(DeployLogin).';
END
GO

USE [DbScriptManager];
GO

IF USER_ID(N'$(AppLogin)') IS NULL
    CREATE USER [$(AppLogin)] FOR LOGIN [$(AppLogin)];
ALTER ROLE db_datareader ADD MEMBER [$(AppLogin)];
ALTER ROLE db_datawriter ADD MEMBER [$(AppLogin)];

IF USER_ID(N'$(DeployLogin)') IS NULL
    CREATE USER [$(DeployLogin)] FOR LOGIN [$(DeployLogin)];
ALTER ROLE db_owner ADD MEMBER [$(DeployLogin)];

PRINT 'Logins and permissions are in place. Next: apply migrate.sql with $(DeployLogin).';
GO
