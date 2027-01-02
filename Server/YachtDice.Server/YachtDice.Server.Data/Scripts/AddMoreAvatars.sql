-- Agrega a la tabla Avatar los 20 avatares del juego que falten.
-- Es necesario porque el jugador guarda su avatar con una llave foranea a esta tabla.
-- Es segura de correr varias veces: solo inserta los avatares que todavia no existen.

USE YachtDiceDB;
GO
SET IDENTITY_INSERT dbo.Avatar ON;

INSERT INTO dbo.Avatar (Id, ImageUrl)
SELECT newAvatar.Id, newAvatar.ImageUrl
FROM (VALUES
    (1, N'avatar_01'),
    (2, N'avatar_02'),
    (3, N'avatar_03'),
    (4, N'avatar_04'),
    (5, N'avatar_05'),
    (6, N'avatar_06'),
    (7, N'avatar_07'),
    (8, N'avatar_08'),
    (9, N'avatar_09'),
    (10, N'avatar_10'),
    (11, N'Avatar_11'),
    (12, N'Avatar_12'),
    (13, N'Avatar_13'),
    (14, N'Avatar_14'),
    (15, N'Avatar_15'),
    (16, N'Avatar_16'),
    (17, N'Avatar_17'),
    (18, N'Avatar_18'),
    (19, N'Avatar_19'),
    (20, N'Avatar_20')
) AS newAvatar (Id, ImageUrl)
WHERE NOT EXISTS (SELECT 1 FROM dbo.Avatar AS existing WHERE existing.Id = newAvatar.Id);

SET IDENTITY_INSERT dbo.Avatar OFF;
GO

SELECT COUNT(*) AS TotalAvatars FROM dbo.Avatar;
