-- Permite guardar las tarjetas de los jugadores de la computadora en la tabla Scorecard, con PlayerId en NULL.
-- Es necesario porque el historial muestra la tarjeta de la computadora y ese jugador no tiene cuenta.
-- La pareja PlayerId y GameId solo debe ser unica para las cuentas: SQL Server toma dos NULL como repetidos, y una
-- partida con dos o mas computadoras no se podia guardar.
-- Es seguro de correr varias veces: quita la llave foranea de PlayerId y las restricciones unicas de la tabla, deja la
-- columna como NULL y vuelve a crear la llave y un indice unico que no toma en cuenta los NULL.

SET QUOTED_IDENTIFIER ON;
GO
USE YachtDiceDB;
GO
DECLARE @dropUniqueSql NVARCHAR(MAX) = N'';

SELECT @dropUniqueSql = @dropUniqueSql + N'ALTER TABLE dbo.Scorecard DROP CONSTRAINT ' + QUOTENAME(name) + N';'
FROM sys.key_constraints
WHERE parent_object_id = OBJECT_ID('dbo.Scorecard') AND type = 'UQ';

EXEC sp_executesql @dropUniqueSql;

DROP INDEX IF EXISTS UQ_Scorecard_PlayerId_GameId ON dbo.Scorecard;
GO
DECLARE @foreignKeyName SYSNAME;
DECLARE @dropSql NVARCHAR(MAX);

SELECT @foreignKeyName = foreignKey.name
FROM sys.foreign_keys AS foreignKey
INNER JOIN sys.foreign_key_columns AS keyColumn ON keyColumn.constraint_object_id = foreignKey.object_id
INNER JOIN sys.columns AS tableColumn
    ON tableColumn.object_id = keyColumn.parent_object_id AND tableColumn.column_id = keyColumn.parent_column_id
WHERE foreignKey.parent_object_id = OBJECT_ID('dbo.Scorecard')
  AND tableColumn.name = 'PlayerId';

IF @foreignKeyName IS NOT NULL
BEGIN
    SET @dropSql = N'ALTER TABLE dbo.Scorecard DROP CONSTRAINT ' + QUOTENAME(@foreignKeyName);
    EXEC sp_executesql @dropSql;
END

ALTER TABLE dbo.Scorecard ALTER COLUMN PlayerId INT NULL;

ALTER TABLE dbo.Scorecard
    ADD CONSTRAINT FK_Scorecard_Player FOREIGN KEY (PlayerId) REFERENCES dbo.Player (Id);

CREATE UNIQUE INDEX UQ_Scorecard_PlayerId_GameId ON dbo.Scorecard (PlayerId, GameId)
WHERE PlayerId IS NOT NULL;
GO

SELECT name, is_nullable FROM sys.columns WHERE object_id = OBJECT_ID('dbo.Scorecard') AND name = 'PlayerId';

SELECT name AS IndexName, filter_definition AS Filter
FROM sys.indexes
WHERE object_id = OBJECT_ID('dbo.Scorecard') AND is_unique = 1 AND is_primary_key = 0;
