ALTER TABLE GTCrmConfiguracionSmtp ADD ServidorImap NVARCHAR(255) NULL;
ALTER TABLE GTCrmConfiguracionSmtp ADD PuertoImap INT NULL;
ALTER TABLE GTCrmConfiguracionSmtp ADD UsaSslImap BIT NULL DEFAULT 1;