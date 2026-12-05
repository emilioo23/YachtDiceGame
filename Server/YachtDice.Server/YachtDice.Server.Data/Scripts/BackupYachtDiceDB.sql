USE master;
GO

-- Guarda un respaldo completo de YachtDiceDB en la carpeta backups del repositorio, que el contenedor de Docker
-- ve como /var/opt/mssql/backup. Se corre antes de una prueba que cambie o borre la base de datos, y el respaldo
-- anterior se reemplaza.
BACKUP DATABASE YachtDiceDB
TO DISK = '/var/opt/mssql/backup/YachtDiceDB.bak'
WITH INIT, FORMAT, CHECKSUM, NAME = 'YachtDiceDB';
GO
