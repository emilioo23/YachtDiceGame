USE YachtDiceDB;
GO

-- Permite el estado Annulled en la tabla GameHistoryPlayer, que es como se guarda una partida anulada porque un
-- jugador perdio la conexion y no volvio a tiempo.
-- Es necesario solo si la tabla tiene un CHECK sobre Status que no acepta Annulled; si no lo tiene, no cambia nada.
-- Es seguro de correr varias veces: solo reemplaza el CHECK si todavia no acepta Annulled.
DECLARE @sql nvarchar(max);
DECLARE @constraintName sysname =
(
    SELECT TOP 1 name
    FROM sys.check_constraints
    WHERE parent_object_id = OBJECT_ID('dbo.GameHistoryPlayer')
      AND definition LIKE '%Status%'
      AND definition NOT LIKE '%Annulled%'
);

IF @constraintName IS NOT NULL
BEGIN
    SET @sql = N'ALTER TABLE dbo.GameHistoryPlayer DROP CONSTRAINT ' + QUOTENAME(@constraintName);
    EXEC (@sql);
    ALTER TABLE dbo.GameHistoryPlayer
        ADD CONSTRAINT CK_GameHistoryPlayer_Status CHECK (Status IN ('Completed', 'Abandoned', 'Annulled'));
END
GO

-- Comprobacion: no debe regresar ninguna fila con un CHECK de Status que no acepte Annulled.
SELECT name, definition
FROM sys.check_constraints
WHERE parent_object_id = OBJECT_ID('dbo.GameHistoryPlayer');
