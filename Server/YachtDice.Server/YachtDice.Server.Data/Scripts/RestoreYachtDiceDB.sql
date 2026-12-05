USE master;
GO

-- Restaura YachtDiceDB en el contenedor de Docker desde backups/YachtDiceDB.bak, ya sea el respaldo hecho con
-- BackupYachtDiceDB.sql o uno de la base local de Windows. Cierra las conexiones abiertas y reemplaza la base
-- actual, así que sirve para regresar al estado de antes de una prueba.
IF DB_ID('YachtDiceDB') IS NOT NULL
BEGIN
    ALTER DATABASE YachtDiceDB SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
END
GO

RESTORE DATABASE YachtDiceDB
FROM DISK = '/var/opt/mssql/backup/YachtDiceDB.bak'
WITH REPLACE, RECOVERY, CHECKSUM,
    MOVE 'YachtDiceDB' TO '/var/opt/mssql/data/YachtDiceDB.mdf',
    MOVE 'YachtDiceDB_log' TO '/var/opt/mssql/data/YachtDiceDB_log.ldf';
GO

ALTER DATABASE YachtDiceDB SET MULTI_USER;
GO
