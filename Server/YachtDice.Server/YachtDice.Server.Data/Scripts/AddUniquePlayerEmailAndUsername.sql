USE YachtDiceDB;
GO

-- Evita que dos jugadores tengan el mismo correo o el mismo nombre de usuario.
-- El servidor ya revisa los dos datos antes de guardar, pero esa revision y el guardado son dos pasos distintos:
-- si dos registros llegan casi al mismo tiempo (o dos servidores apuntan a la misma base), los dos pasan la revision y
-- se guardan. Con estos indices unicos la base de datos rechaza al segundo y el servidor le responde que el correo o el
-- usuario ya existen.
-- Los indices comparan con la collation de la columna (normalmente sin distinguir mayusculas de minusculas).
-- Si ya hay cuentas repetidas, el script las muestra y se detiene sin crear nada: hay que borrar o corregir esas
-- cuentas y volver a correrlo.
-- Es seguro de correr varias veces: solo crea lo que todavia no existe.
IF EXISTS (SELECT 1 FROM dbo.Player GROUP BY Email HAVING COUNT(*) > 1)
BEGIN
    SELECT Email, COUNT(*) AS Repetidas, MIN(Id) AS PrimeraCuenta, MAX(Id) AS UltimaCuenta
    FROM dbo.Player
    GROUP BY Email
    HAVING COUNT(*) > 1;

    THROW 50001, 'Hay correos repetidos en dbo.Player. Corrigelos y vuelve a correr el script.', 1;
END
GO

IF EXISTS (SELECT 1 FROM dbo.Player GROUP BY Username HAVING COUNT(*) > 1)
BEGIN
    SELECT Username, COUNT(*) AS Repetidas, MIN(Id) AS PrimeraCuenta, MAX(Id) AS UltimaCuenta
    FROM dbo.Player
    GROUP BY Username
    HAVING COUNT(*) > 1;

    THROW 50002, 'Hay nombres de usuario repetidos en dbo.Player. Corrigelos y vuelve a correr el script.', 1;
END
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE object_id = OBJECT_ID('dbo.Player') AND name = 'UQ_Player_Email')
BEGIN
    CREATE UNIQUE INDEX UQ_Player_Email ON dbo.Player (Email);
END
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE object_id = OBJECT_ID('dbo.Player') AND name = 'UQ_Player_Username')
BEGIN
    CREATE UNIQUE INDEX UQ_Player_Username ON dbo.Player (Username);
END
GO

-- Comprobacion: deben aparecer los dos indices unicos (IsUnique = 1).
SELECT name AS IndexName, is_unique AS IsUnique FROM sys.indexes
WHERE object_id = OBJECT_ID('dbo.Player') AND name IN ('UQ_Player_Email', 'UQ_Player_Username');
