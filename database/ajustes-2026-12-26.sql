-- Ajustes pedidos por Viper: sin blancos, accesorios y marcas que ya no se ofrecen (no se borra nada)
BEGIN;
UPDATE "Departments" SET "IsActive"=false WHERE "Name"='Blancos y cobijas';
UPDATE "ProductTypes" SET "IsActive"=false WHERE "DepartmentId" IN (SELECT "DepartmentId" FROM "Departments" WHERE "Name"='Blancos y cobijas');
INSERT INTO "Departments" ("Name","Description","IsActive") SELECT 'Accesorios','Gorras, gorros, bufandas, pashminas y calcetines',true WHERE NOT EXISTS (SELECT 1 FROM "Departments" WHERE "Name"='Accesorios');
UPDATE "Departments" SET "IsActive"=true, "Description"='Gorras, gorros, bufandas, pashminas y calcetines' WHERE "Name"='Accesorios';
INSERT INTO "ProductTypes" ("Name","IsActive","DepartmentId") SELECT 'Gorra',true,(SELECT "DepartmentId" FROM "Departments" WHERE "Name"='Accesorios') WHERE NOT EXISTS (SELECT 1 FROM "ProductTypes" WHERE lower("Name")=lower('Gorra'));
INSERT INTO "ProductTypeSizes" ("ProductTypeId","SizeId") SELECT t."ProductTypeId",s."SizeId" FROM "ProductTypes" t, "Sizes" s WHERE t."Name"='Gorra' AND s."Name" IN ('Unitalla') ON CONFLICT DO NOTHING;
INSERT INTO "ProductTypes" ("Name","IsActive","DepartmentId") SELECT 'Gorro',true,(SELECT "DepartmentId" FROM "Departments" WHERE "Name"='Accesorios') WHERE NOT EXISTS (SELECT 1 FROM "ProductTypes" WHERE lower("Name")=lower('Gorro'));
INSERT INTO "ProductTypeSizes" ("ProductTypeId","SizeId") SELECT t."ProductTypeId",s."SizeId" FROM "ProductTypes" t, "Sizes" s WHERE t."Name"='Gorro' AND s."Name" IN ('Unitalla') ON CONFLICT DO NOTHING;
INSERT INTO "ProductTypes" ("Name","IsActive","DepartmentId") SELECT 'Bufanda',true,(SELECT "DepartmentId" FROM "Departments" WHERE "Name"='Accesorios') WHERE NOT EXISTS (SELECT 1 FROM "ProductTypes" WHERE lower("Name")=lower('Bufanda'));
INSERT INTO "ProductTypeSizes" ("ProductTypeId","SizeId") SELECT t."ProductTypeId",s."SizeId" FROM "ProductTypes" t, "Sizes" s WHERE t."Name"='Bufanda' AND s."Name" IN ('Unitalla') ON CONFLICT DO NOTHING;
INSERT INTO "ProductTypes" ("Name","IsActive","DepartmentId") SELECT 'Pashmina',true,(SELECT "DepartmentId" FROM "Departments" WHERE "Name"='Accesorios') WHERE NOT EXISTS (SELECT 1 FROM "ProductTypes" WHERE lower("Name")=lower('Pashmina'));
INSERT INTO "ProductTypeSizes" ("ProductTypeId","SizeId") SELECT t."ProductTypeId",s."SizeId" FROM "ProductTypes" t, "Sizes" s WHERE t."Name"='Pashmina' AND s."Name" IN ('Unitalla') ON CONFLICT DO NOTHING;
INSERT INTO "ProductTypes" ("Name","IsActive","DepartmentId") SELECT 'Calcetines',true,(SELECT "DepartmentId" FROM "Departments" WHERE "Name"='Accesorios') WHERE NOT EXISTS (SELECT 1 FROM "ProductTypes" WHERE lower("Name")=lower('Calcetines'));
INSERT INTO "ProductTypeSizes" ("ProductTypeId","SizeId") SELECT t."ProductTypeId",s."SizeId" FROM "ProductTypes" t, "Sizes" s WHERE t."Name"='Calcetines' AND s."Name" IN ('Unitalla','CH','M','G') ON CONFLICT DO NOTHING;
UPDATE "Brands" SET "IsActive"=false WHERE lower("Name") IN ('baby creysi','baby mink','britos','vianney','yale','yazbek','carter''s','champion','chazari','cklass','columbia','epk','ferrioni','lee','mayoral','old navy','providencia','san marcos','scappino','shein','under armour');
COMMIT;
