-- APIzza - agrega roles a una base que YA existe (no borra datos).
-- OPCIONAL: la web ya hace esto sola al arrancar. Sirve si preferís hacerlo a mano en Workbench/DBeaver.
USE 5to_apizza;

ALTER TABLE Clientes
    ADD COLUMN Rol VARCHAR(20) NOT NULL DEFAULT 'cliente';

-- La cuenta admin (admin@apizza.local) la crea la web al arrancar, con la contraseña de appsettings.json.
-- Si querés convertir en admin a una cuenta que ya existe:
-- UPDATE Clientes SET Rol = 'admin' WHERE Email = 'tu_correo@ejemplo.com';
