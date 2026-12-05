USE master;
GO

-- Crea en el contenedor de Docker el inicio de sesión del juego y el del administrador, y los une con los
-- usuarios que ya trae la base restaurada. Las contraseñas se pasan al correrlo con sqlcmd -v AppPassword=...
-- AdminPassword=... y no se guardan en ningún archivo. Es seguro de correr varias veces.
IF SUSER_ID('YachtAppUser') IS NULL
BEGIN
    CREATE LOGIN YachtAppUser WITH PASSWORD = '$(AppPassword)', DEFAULT_DATABASE = YachtDiceDB;
END
GO

IF SUSER_ID('YachtDBAdmin') IS NULL
BEGIN
    CREATE LOGIN YachtDBAdmin WITH PASSWORD = '$(AdminPassword)', DEFAULT_DATABASE = YachtDiceDB;
END
GO

USE YachtDiceDB;
GO

ALTER USER YachtAppUser WITH LOGIN = YachtAppUser;
ALTER USER YachtDBAdmin WITH LOGIN = YachtDBAdmin;
GO
