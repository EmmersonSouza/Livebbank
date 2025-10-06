-- Script para inserir clientes de exemplo no banco de dados
-- Execute este script após criar as tabelas

INSERT INTO "Clients" ("Id", "UniqueId", "CreatedAt", "UpdatedAt", "DeletedAt", "IsDeleted", "ClientId", "ClientSecret", "Name", "Description", "IsActive", "LastUsedAt")
VALUES 
    (1, gen_random_uuid(), NOW(), NULL, NULL, false, 'livebbank-frontend', 'livebbank-secret-key-2024', 'Livebbank Frontend', 'Cliente principal do frontend Livebbank', true, NULL),
    (2, gen_random_uuid(), NOW(), NULL, NULL, false, 'livebbank-mobile', 'mobile-secret-key-2024', 'Livebbank Mobile App', 'Aplicativo mobile do Livebbank', true, NULL),
    (3, gen_random_uuid(), NOW(), NULL, NULL, false, 'livebbank-admin', 'admin-secret-key-2024', 'Livebbank Admin Panel', 'Painel administrativo do Livebbank', true, NULL);

-- Para resetar o auto increment do ID (caso necessário)
-- ALTER SEQUENCE "Clients_Id_seq" RESTART WITH 4;
