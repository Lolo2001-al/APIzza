-- Ejecutar una sola vez en DBeaver si ya tenés creada la base APIzza.
USE 5to_apizza;
ALTER TABLE Clientes ADD COLUMN PasswordHash VARCHAR(500) NULL;
