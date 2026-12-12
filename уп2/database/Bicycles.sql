-- Bicycles — первичная настройка для SQL Server.
-- Откройте весь файл в SSMS и выполните F5 без выделения отдельных строк.
USE [master];
GO

IF DB_ID(N'Bicycles') IS NULL
BEGIN
    EXEC(N'CREATE DATABASE [Bicycles];');
END;
GO

USE [Bicycles];
SET NOCOUNT ON;
SET XACT_ABORT ON;
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_PADDING ON;

IF DB_NAME() <> N'Bicycles'
BEGIN
    RAISERROR(N'Выбрана неверная база данных. Выполните SQL-файл целиком.', 16, 1);
    RETURN;
END;

IF @@TRANCOUNT <> 0
BEGIN
    RAISERROR(N'Откройте новое окно запроса без активной транзакции и запустите файл целиком.', 16, 1);
    RETURN;
END;

BEGIN TRY
    BEGIN TRANSACTION;

    DECLARE @SetupLock INT;
    EXEC @SetupLock = sys.sp_getapplock
        @Resource = N'UP02 initial database setup',
        @LockMode = 'Exclusive',
        @LockOwner = 'Transaction',
        @LockTimeout = 10000;
    IF @SetupLock < 0
        RAISERROR(N'Инициализация уже выполняется в другом окне или блокировка недоступна.', 16, 1);

    IF EXISTS (SELECT 1 FROM sys.tables WHERE is_ms_shipped = 0 AND name <> N'sysdiagrams')
    BEGIN
        COMMIT TRANSACTION;
        PRINT N'База Bicycles уже содержит таблицы. Инициализация пропущена, данные сохранены. Список таблиц и строк ниже.';
    END
    ELSE
    BEGIN
-- Исходная схема и учебные данные.
-- СПРАВОЧНИКИ
CREATE TABLE dbo.Roles (
    RoleId TINYINT NOT NULL PRIMARY KEY,
    RoleName NVARCHAR(60) NOT NULL UNIQUE
);
CREATE TABLE dbo.Categories (
    CategoryId INT NOT NULL PRIMARY KEY,
    CategoryName NVARCHAR(120) NOT NULL UNIQUE
);
CREATE TABLE dbo.Manufacturers (
    ManufacturerId INT NOT NULL PRIMARY KEY,
    ManufacturerName NVARCHAR(120) NOT NULL UNIQUE
);
CREATE TABLE dbo.Suppliers (
    SupplierId INT NOT NULL PRIMARY KEY,
    SupplierName NVARCHAR(120) NOT NULL UNIQUE
);
CREATE TABLE dbo.OrderStatuses (
    StatusId INT NOT NULL PRIMARY KEY,
    StatusName NVARCHAR(60) NOT NULL UNIQUE
);
CREATE TABLE dbo.PickupPoints (
    PickupPointId INT NOT NULL PRIMARY KEY,
    PostalCode CHAR(6) NOT NULL,
    City NVARCHAR(100) NOT NULL,
    Street NVARCHAR(160) NOT NULL,
    HouseNumber NVARCHAR(20) NULL,
    CONSTRAINT CK_PickupPoints_PostalCode CHECK (PostalCode NOT LIKE '%[^0-9]%')
);

CREATE TABLE dbo.Users (
    UserId INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    RoleId TINYINT NOT NULL,
    FullName NVARCHAR(160) NOT NULL,
    Login NVARCHAR(160) NOT NULL UNIQUE,
    [Password] NVARCHAR(255) NOT NULL,
    CONSTRAINT FK_Users_Roles FOREIGN KEY (RoleId)
        REFERENCES dbo.Roles(RoleId)
);
CREATE TABLE dbo.Products (
    ProductId INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    Article NVARCHAR(30) NOT NULL UNIQUE,
    ProductName NVARCHAR(350) NOT NULL,
    Unit NVARCHAR(30) NOT NULL,
    Price DECIMAL(12,2) NOT NULL,
    SupplierId INT NOT NULL,
    ManufacturerId INT NOT NULL,
    CategoryId INT NOT NULL,
    DiscountPercent DECIMAL(5,2) NOT NULL CONSTRAINT DF_Products_Discount DEFAULT(0),
    StockQuantity INT NOT NULL CONSTRAINT DF_Products_Stock DEFAULT(0),
    Description NVARCHAR(MAX) NULL,
    ImageFileName NVARCHAR(260) NULL,
    CONSTRAINT FK_Products_Suppliers FOREIGN KEY (SupplierId)
        REFERENCES dbo.Suppliers(SupplierId),
    CONSTRAINT FK_Products_Manufacturers FOREIGN KEY (ManufacturerId)
        REFERENCES dbo.Manufacturers(ManufacturerId),
    CONSTRAINT FK_Products_Categories FOREIGN KEY (CategoryId)
        REFERENCES dbo.Categories(CategoryId),
    CONSTRAINT CK_Products_Price CHECK (Price >= 0),
    CONSTRAINT CK_Products_Discount CHECK (DiscountPercent >= 0 AND DiscountPercent <= 100),
    CONSTRAINT CK_Products_Stock CHECK (StockQuantity >= 0)
);
CREATE TABLE dbo.Orders (
    OrderId INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    UserId INT NOT NULL,
    PickupPointId INT NOT NULL,
    StatusId INT NOT NULL,
    OrderDate DATE NULL,  -- заказ №7: недопустимое 30.02.2023 из файла
    DeliveryDate DATE NOT NULL,
    PickupCode INT NOT NULL,
    CONSTRAINT FK_Orders_Users FOREIGN KEY (UserId)
        REFERENCES dbo.Users(UserId),
    CONSTRAINT FK_Orders_PickupPoints FOREIGN KEY (PickupPointId)
        REFERENCES dbo.PickupPoints(PickupPointId),
    CONSTRAINT FK_Orders_Statuses FOREIGN KEY (StatusId)
        REFERENCES dbo.OrderStatuses(StatusId),
    CONSTRAINT CK_Orders_Dates CHECK (OrderDate IS NULL OR DeliveryDate >= OrderDate)
);
CREATE TABLE dbo.OrderItems (
    OrderId INT NOT NULL,
    ProductId INT NOT NULL,
    Quantity INT NOT NULL,
    CONSTRAINT PK_OrderItems PRIMARY KEY (OrderId, ProductId),
    CONSTRAINT FK_OrderItems_Orders FOREIGN KEY (OrderId)
        REFERENCES dbo.Orders(OrderId),
    CONSTRAINT FK_OrderItems_Products FOREIGN KEY (ProductId)
        REFERENCES dbo.Products(ProductId),
    CONSTRAINT CK_OrderItems_Quantity CHECK (Quantity > 0)
);

    INSERT INTO dbo.Roles(RoleId, RoleName) VALUES (1, N'Администратор');
    INSERT INTO dbo.Roles(RoleId, RoleName) VALUES (2, N'Менеджер');
    INSERT INTO dbo.Roles(RoleId, RoleName) VALUES (3, N'Авторизированный клиент');
    -- Categories
    INSERT INTO dbo.Categories(CategoryId, CategoryName) VALUES (1, N'Велосипед взрослый горный');
    INSERT INTO dbo.Categories(CategoryId, CategoryName) VALUES (2, N'Велосипед городской подростковый');
    INSERT INTO dbo.Categories(CategoryId, CategoryName) VALUES (3, N'Велосипед городской взрослый');
    INSERT INTO dbo.Categories(CategoryId, CategoryName) VALUES (4, N'Велосипед детский горный');
    INSERT INTO dbo.Categories(CategoryId, CategoryName) VALUES (5, N'Велосипед детский городской');
    -- Manufacturers
    INSERT INTO dbo.Manufacturers(ManufacturerId, ManufacturerName) VALUES (1, N'Slash');
    INSERT INTO dbo.Manufacturers(ManufacturerId, ManufacturerName) VALUES (2, N'Shimano');
    INSERT INTO dbo.Manufacturers(ManufacturerId, ManufacturerName) VALUES (3, N'Skill bike');
    INSERT INTO dbo.Manufacturers(ManufacturerId, ManufacturerName) VALUES (4, N'NEXT');
    INSERT INTO dbo.Manufacturers(ManufacturerId, ManufacturerName) VALUES (5, N'Aero');
    INSERT INTO dbo.Manufacturers(ManufacturerId, ManufacturerName) VALUES (6, N'Fizard');
    INSERT INTO dbo.Manufacturers(ManufacturerId, ManufacturerName) VALUES (7, N'kari');
    -- Suppliers
    INSERT INTO dbo.Suppliers(SupplierId, SupplierName) VALUES (1, N'ВелоСтрана');
    INSERT INTO dbo.Suppliers(SupplierId, SupplierName) VALUES (2, N'ЯндексМаркет');
    INSERT INTO dbo.Suppliers(SupplierId, SupplierName) VALUES (3, N'Скилс');
    INSERT INTO dbo.Suppliers(SupplierId, SupplierName) VALUES (4, N'ПерспективаГрупп');
    INSERT INTO dbo.Suppliers(SupplierId, SupplierName) VALUES (5, N'kari');
    -- OrderStatuses
    INSERT INTO dbo.OrderStatuses(StatusId, StatusName) VALUES (1, N'Новый');
    INSERT INTO dbo.OrderStatuses(StatusId, StatusName) VALUES (2, N'Завершен');
    -- Пункты выдачи: номера присвоены в порядке строк исходной таблицы (1..36).
    INSERT INTO dbo.PickupPoints(PickupPointId, PostalCode, City, Street, HouseNumber) VALUES (1, '420151', N'г. Лесной', N'ул. Вишневая', N'32');
    INSERT INTO dbo.PickupPoints(PickupPointId, PostalCode, City, Street, HouseNumber) VALUES (2, '125061', N'г. Лесной', N'ул. Подгорная', N'8');
    INSERT INTO dbo.PickupPoints(PickupPointId, PostalCode, City, Street, HouseNumber) VALUES (3, '630370', N'г. Лесной', N'ул. Шоссейная', N'24');
    INSERT INTO dbo.PickupPoints(PickupPointId, PostalCode, City, Street, HouseNumber) VALUES (4, '400562', N'г. Лесной', N'ул. Зеленая', N'32');
    INSERT INTO dbo.PickupPoints(PickupPointId, PostalCode, City, Street, HouseNumber) VALUES (5, '614510', N'г. Лесной', N'ул. Маяковского', N'47');
    INSERT INTO dbo.PickupPoints(PickupPointId, PostalCode, City, Street, HouseNumber) VALUES (6, '410542', N'г. Лесной', N'ул. Светлая', N'46');
    INSERT INTO dbo.PickupPoints(PickupPointId, PostalCode, City, Street, HouseNumber) VALUES (7, '620839', N'г. Лесной', N'ул. Цветочная', N'8');
    INSERT INTO dbo.PickupPoints(PickupPointId, PostalCode, City, Street, HouseNumber) VALUES (8, '443890', N'г. Лесной', N'ул. Коммунистическая', N'1');
    INSERT INTO dbo.PickupPoints(PickupPointId, PostalCode, City, Street, HouseNumber) VALUES (9, '603379', N'г. Лесной', N'ул. Спортивная', N'46');
    INSERT INTO dbo.PickupPoints(PickupPointId, PostalCode, City, Street, HouseNumber) VALUES (10, '603721', N'г. Лесной', N'ул. Гоголя', N'41');
    INSERT INTO dbo.PickupPoints(PickupPointId, PostalCode, City, Street, HouseNumber) VALUES (11, '410172', N'г. Лесной', N'ул. Северная', N'13');
    INSERT INTO dbo.PickupPoints(PickupPointId, PostalCode, City, Street, HouseNumber) VALUES (12, '614611', N'г. Лесной', N'ул. Молодежная', N'50');
    INSERT INTO dbo.PickupPoints(PickupPointId, PostalCode, City, Street, HouseNumber) VALUES (13, '454311', N'г. Лесной', N'ул. Новая', N'19');
    INSERT INTO dbo.PickupPoints(PickupPointId, PostalCode, City, Street, HouseNumber) VALUES (14, '660007', N'г. Лесной', N'ул. Октябрьская', N'19');
    INSERT INTO dbo.PickupPoints(PickupPointId, PostalCode, City, Street, HouseNumber) VALUES (15, '603036', N'г. Лесной', N'ул. Садовая', N'4');
    INSERT INTO dbo.PickupPoints(PickupPointId, PostalCode, City, Street, HouseNumber) VALUES (16, '394060', N'г. Лесной', N'ул. Фрунзе', N'43');
    INSERT INTO dbo.PickupPoints(PickupPointId, PostalCode, City, Street, HouseNumber) VALUES (17, '410661', N'г. Лесной', N'ул. Школьная', N'50');
    INSERT INTO dbo.PickupPoints(PickupPointId, PostalCode, City, Street, HouseNumber) VALUES (18, '625590', N'г. Лесной', N'ул. Коммунистическая', N'20');
    INSERT INTO dbo.PickupPoints(PickupPointId, PostalCode, City, Street, HouseNumber) VALUES (19, '625683', N'г. Лесной', N'ул. 8 Марта', NULL);
    INSERT INTO dbo.PickupPoints(PickupPointId, PostalCode, City, Street, HouseNumber) VALUES (20, '450983', N'г. Лесной', N'ул. Комсомольская', N'26');
    INSERT INTO dbo.PickupPoints(PickupPointId, PostalCode, City, Street, HouseNumber) VALUES (21, '394782', N'г. Лесной', N'ул. Чехова', N'3');
    INSERT INTO dbo.PickupPoints(PickupPointId, PostalCode, City, Street, HouseNumber) VALUES (22, '603002', N'г. Лесной', N'ул. Дзержинского', N'28');
    INSERT INTO dbo.PickupPoints(PickupPointId, PostalCode, City, Street, HouseNumber) VALUES (23, '450558', N'г. Лесной', N'ул. Набережная', N'30');
    INSERT INTO dbo.PickupPoints(PickupPointId, PostalCode, City, Street, HouseNumber) VALUES (24, '344288', N'г. Лесной', N'ул. Чехова', N'1');
    INSERT INTO dbo.PickupPoints(PickupPointId, PostalCode, City, Street, HouseNumber) VALUES (25, '614164', N'г. Лесной', N'ул. Степная', N'30');
    INSERT INTO dbo.PickupPoints(PickupPointId, PostalCode, City, Street, HouseNumber) VALUES (26, '394242', N'г. Лесной', N'ул. Коммунистическая', N'43');
    INSERT INTO dbo.PickupPoints(PickupPointId, PostalCode, City, Street, HouseNumber) VALUES (27, '660540', N'г. Лесной', N'ул. Солнечная', N'25');
    INSERT INTO dbo.PickupPoints(PickupPointId, PostalCode, City, Street, HouseNumber) VALUES (28, '125837', N'г. Лесной', N'ул. Шоссейная', N'40');
    INSERT INTO dbo.PickupPoints(PickupPointId, PostalCode, City, Street, HouseNumber) VALUES (29, '125703', N'г. Лесной', N'ул. Партизанская', N'49');
    INSERT INTO dbo.PickupPoints(PickupPointId, PostalCode, City, Street, HouseNumber) VALUES (30, '625283', N'г. Лесной', N'ул. Победы', N'46');
    INSERT INTO dbo.PickupPoints(PickupPointId, PostalCode, City, Street, HouseNumber) VALUES (31, '614753', N'г. Лесной', N'ул. Полевая', N'35');
    INSERT INTO dbo.PickupPoints(PickupPointId, PostalCode, City, Street, HouseNumber) VALUES (32, '426030', N'г. Лесной', N'ул. Маяковского', N'44');
    INSERT INTO dbo.PickupPoints(PickupPointId, PostalCode, City, Street, HouseNumber) VALUES (33, '450375', N'г. Лесной', N'ул. Клубная', N'44');
    INSERT INTO dbo.PickupPoints(PickupPointId, PostalCode, City, Street, HouseNumber) VALUES (34, '625560', N'г. Лесной', N'ул. Некрасова', N'12');
    INSERT INTO dbo.PickupPoints(PickupPointId, PostalCode, City, Street, HouseNumber) VALUES (35, '630201', N'г. Лесной', N'ул. Комсомольская', N'17');
    INSERT INTO dbo.PickupPoints(PickupPointId, PostalCode, City, Street, HouseNumber) VALUES (36, '190949', N'г. Лесной', N'ул. Мичурина', N'26');
    -- Пользователи. Пароли исходные, только для учебного задания.
    SET IDENTITY_INSERT dbo.Users ON;
    INSERT INTO dbo.Users(UserId, RoleId, FullName, Login, [Password]) VALUES (1, 1, N'Никифорова Весения Николаевна', N'94d5ous@gmail.com', N'uzWC67');
    INSERT INTO dbo.Users(UserId, RoleId, FullName, Login, [Password]) VALUES (2, 1, N'Сазонов Руслан Германович', N'uth4iz@mail.com', N'2L6KZG');
    INSERT INTO dbo.Users(UserId, RoleId, FullName, Login, [Password]) VALUES (3, 1, N'Одинцов Серафим Артёмович', N'5d4zbu@tutanota.com', N'rwVDh9');
    INSERT INTO dbo.Users(UserId, RoleId, FullName, Login, [Password]) VALUES (4, 2, N'Ситдикова Елена Анатольевна', N'ptec8ym@yahoo.com', N'LdNyos');
    INSERT INTO dbo.Users(UserId, RoleId, FullName, Login, [Password]) VALUES (5, 2, N'Ворсин Петр Евгеньевич', N'1qz4kw@mail.com', N'gynQMT');
    INSERT INTO dbo.Users(UserId, RoleId, FullName, Login, [Password]) VALUES (6, 2, N'Старикова Елена Павловна', N'4np6se@mail.com', N'AtnDjr');
    INSERT INTO dbo.Users(UserId, RoleId, FullName, Login, [Password]) VALUES (7, 3, N'Никифорова Анна Семеновна', N'yzls62@outlook.com', N'JlFRCZ');
    INSERT INTO dbo.Users(UserId, RoleId, FullName, Login, [Password]) VALUES (8, 3, N'Стелина Евгения Петровна', N'1diph5e@tutanota.com', N'8ntwUp');
    INSERT INTO dbo.Users(UserId, RoleId, FullName, Login, [Password]) VALUES (9, 3, N'Михайлюк Анна Вячеславовна', N'tjde7c@yahoo.com', N'YOyhfR');
    INSERT INTO dbo.Users(UserId, RoleId, FullName, Login, [Password]) VALUES (10, 3, N'Степанов Михаил Артёмович', N'wpmrc3do@tutanota.com', N'RSbvHv');
    SET IDENTITY_INSERT dbo.Users OFF;
    -- Товары: ProductId — числовой авто-ID, Article — исходный уникальный артикул.
    SET IDENTITY_INSERT dbo.Products ON;
    INSERT INTO dbo.Products
       (ProductId, Article, ProductName, Unit, Price, SupplierId, ManufacturerId, CategoryId, DiscountPercent, StockQuantity, Description, ImageFileName)
    VALUES (1, N'А112Т4', N'Велосипед взрослый горный Slash Stream 27.5 колеса (2025) 17" Черный (162-172 см)', N'шт.', 19775.00, 1, 1, 1, 30.00, 15, N'Горный велосипед Slash Stream 27.5 (2025) – легкий и надежный компаньон для поездок по пересеченной местности. Мощные шатуны интенсивно передают усилия мышц на вал каретки.', N'1.jpg');
    INSERT INTO dbo.Products
       (ProductId, Article, ProductName, Unit, Price, SupplierId, ManufacturerId, CategoryId, DiscountPercent, StockQuantity, Description, ImageFileName)
    VALUES (2, N'G843H5', N'Велосипед взрослый горный Slash Stream 27.5 колеса (2025) 19" Синий (172-182 см)', N'шт.', 19791.00, 1, 1, 1, 30.00, 9, N'В комплектацию включены дисковые механические тормоза RPT DSC-310. Особый упор разработчики рамы данной модели сделали на увеличение прочности мест наибольшей нагрузки.', N'2.jpg');
    INSERT INTO dbo.Products
       (ProductId, Article, ProductName, Unit, Price, SupplierId, ManufacturerId, CategoryId, DiscountPercent, StockQuantity, Description, ImageFileName)
    VALUES (3, N'D325D4', N'Велосипед городской подростковый серый', N'шт.', 9919.00, 2, 2, 2, 5.00, 12, N'Городской подростковый велосипед - идеальный выбор для активного образа жизни!
Откройте для себя комфорт и свободу передвижения с нашим стильным городским велосипедом.', N'3.jpg');
    INSERT INTO dbo.Products
       (ProductId, Article, ProductName, Unit, Price, SupplierId, ManufacturerId, CategoryId, DiscountPercent, StockQuantity, Description, ImageFileName)
    VALUES (4, N'S432T5', N'Велосипед Skill Bike 3051, городской, 21 скорость, сталь, 29" колеса, черно-красный', N'шт.', 16442.00, 3, 3, 3, 15.00, 15, N'SKILL BIKE модель 3051 - горный велосипед на спицах, обеспечивающий уверенную и комфортную езду как по городским улицам, так и по горной местности.', N'4.jpg');
    INSERT INTO dbo.Products
       (ProductId, Article, ProductName, Unit, Price, SupplierId, ManufacturerId, CategoryId, DiscountPercent, StockQuantity, Description, ImageFileName)
    VALUES (5, N'F325D4', N'Велосипед Skillbike 3052, горный, складной, рама 17 дюймов, колеса 26 дюймов, 21 скорость', N'шт.', 17985.00, 3, 3, 1, 18.00, 50, N'SKILL BIKE модель 3052 - велосипед складной, предназначен для тех, кто ценит комфорт, стиль и максимальную мобильность. Горный велосипед легко помещается в багажник и идеально подходит для активных поездок в городской суете.', N'5.jpg');
    INSERT INTO dbo.Products
       (ProductId, Article, ProductName, Unit, Price, SupplierId, ManufacturerId, CategoryId, DiscountPercent, StockQuantity, Description, ImageFileName)
    VALUES (6, N'G432G6', N'Велосипед Skill Bike 3053, горный, двухподвесный, рама 17 дюймов, колеса 26 дюймов, 21 скорость', N'шт.', 17621.00, 3, 3, 1, 20.00, 0, N'SKILL BIKE модель 3053 - горный велосипед на литых дисках, имеет амортизаторы как на переднем, так и на заднем колесе.', N'6.jpg');
    INSERT INTO dbo.Products
       (ProductId, Article, ProductName, Unit, Price, SupplierId, ManufacturerId, CategoryId, DiscountPercent, StockQuantity, Description, ImageFileName)
    VALUES (7, N'H542F5', N'Велосипед MILANO M300, горный, для взрослых, 26", 7 скоростей', N'шт.', 13509.00, 4, 4, 1, 4.00, 5, N'Горный велосипед MILANO M300 с диаметром колес 26 дюйма подойдет для подростков и взрослых, без усилий позволит преодолевать любые непроходимые каменистые поверхности и зоны бездорожья.', N'7.jpg');
    INSERT INTO dbo.Products
       (ProductId, Article, ProductName, Unit, Price, SupplierId, ManufacturerId, CategoryId, DiscountPercent, StockQuantity, Description, ImageFileName)
    VALUES (8, N'C346F5', N'Горный велосипед скоростной, колёса 24", рама - 14", черно-красный', N'шт.', 15212.00, 4, 5, 4, 5.00, 4, N'Горный велосипед – это надежный и стильный выбор для любителей активного отдыха. Удобное седло из искусственной кожи и наличие подножки добавляют удобства во время поездок.', N'8.jpg');
    INSERT INTO dbo.Products
       (ProductId, Article, ProductName, Unit, Price, SupplierId, ManufacturerId, CategoryId, DiscountPercent, StockQuantity, Description, ImageFileName)
    VALUES (9, N'F256G6', N'26" Велосипед Fizard, 15" алюминий, дисковые тормоза, 21 скорость, серый', N'шт.', 15126.00, 4, 6, 4, 25.00, 3, N'Горный велосипед Fizard — надёжный универсальный маунтинбайк для города и бездорожья.', N'9.jpg');
    INSERT INTO dbo.Products
       (ProductId, Article, ProductName, Unit, Price, SupplierId, ManufacturerId, CategoryId, DiscountPercent, StockQuantity, Description, ImageFileName)
    VALUES (10, N'J532V5', N'Велосипед двухколесный детский 14 дюймов, со светящимися колесами, черный', N'шт.', 6417.00, 5, 7, 5, 8.00, 6, N'Велосипед двухколесный детский 14 дюймов от Kari - это надежный и безопасный транспорт для вашего ребенка.', NULL);
    SET IDENTITY_INSERT dbo.Products OFF;
    -- Заказы (даты Excel преобразованы из числовых значений).
    SET IDENTITY_INSERT dbo.Orders ON;
    INSERT INTO dbo.Orders(OrderId, UserId, PickupPointId, StatusId, OrderDate, DeliveryDate, PickupCode)
    VALUES (1, 10, 1, 1, CONVERT(date, N'2023-02-27', 23), CONVERT(date, N'2023-04-20', 23), 901);
    INSERT INTO dbo.Orders(OrderId, UserId, PickupPointId, StatusId, OrderDate, DeliveryDate, PickupCode)
    VALUES (2, 1, 11, 1, CONVERT(date, N'2022-09-28', 23), CONVERT(date, N'2023-04-21', 23), 902);
    INSERT INTO dbo.Orders(OrderId, UserId, PickupPointId, StatusId, OrderDate, DeliveryDate, PickupCode)
    VALUES (3, 2, 2, 1, CONVERT(date, N'2023-03-21', 23), CONVERT(date, N'2023-04-22', 23), 903);
    INSERT INTO dbo.Orders(OrderId, UserId, PickupPointId, StatusId, OrderDate, DeliveryDate, PickupCode)
    VALUES (4, 3, 11, 2, CONVERT(date, N'2023-02-20', 23), CONVERT(date, N'2023-04-23', 23), 904);
    INSERT INTO dbo.Orders(OrderId, UserId, PickupPointId, StatusId, OrderDate, DeliveryDate, PickupCode)
    VALUES (5, 10, 2, 2, CONVERT(date, N'2023-03-17', 23), CONVERT(date, N'2023-04-24', 23), 905);
    INSERT INTO dbo.Orders(OrderId, UserId, PickupPointId, StatusId, OrderDate, DeliveryDate, PickupCode)
    VALUES (6, 1, 15, 2, CONVERT(date, N'2023-03-01', 23), CONVERT(date, N'2023-04-25', 23), 906);
    -- ИСХОДНАЯ ОШИБКА: заказ №7, OrderDate='30.02.2023'; сохранён NULL без подмены даты.
    INSERT INTO dbo.Orders(OrderId, UserId, PickupPointId, StatusId, OrderDate, DeliveryDate, PickupCode)
    VALUES (7, 2, 3, 2, NULL, CONVERT(date, N'2023-04-26', 23), 907);
    INSERT INTO dbo.Orders(OrderId, UserId, PickupPointId, StatusId, OrderDate, DeliveryDate, PickupCode)
    VALUES (8, 3, 19, 1, CONVERT(date, N'2023-03-31', 23), CONVERT(date, N'2023-04-27', 23), 908);
    INSERT INTO dbo.Orders(OrderId, UserId, PickupPointId, StatusId, OrderDate, DeliveryDate, PickupCode)
    VALUES (9, 10, 5, 1, CONVERT(date, N'2023-04-02', 23), CONVERT(date, N'2023-04-28', 23), 909);
    INSERT INTO dbo.Orders(OrderId, UserId, PickupPointId, StatusId, OrderDate, DeliveryDate, PickupCode)
    VALUES (10, 10, 19, 1, CONVERT(date, N'2023-04-03', 23), CONVERT(date, N'2023-04-29', 23), 910);
    SET IDENTITY_INSERT dbo.Orders OFF;
    -- Развёрнутый состав заказов: по два товара в каждой исходной строке.
    INSERT INTO dbo.OrderItems(OrderId, ProductId, Quantity) VALUES (1, 1, 2); -- А112Т4
    INSERT INTO dbo.OrderItems(OrderId, ProductId, Quantity) VALUES (1, 2, 2); -- G843H5
    INSERT INTO dbo.OrderItems(OrderId, ProductId, Quantity) VALUES (2, 2, 1); -- G843H5
    INSERT INTO dbo.OrderItems(OrderId, ProductId, Quantity) VALUES (2, 1, 1); -- А112Т4
    INSERT INTO dbo.OrderItems(OrderId, ProductId, Quantity) VALUES (3, 3, 10); -- D325D4
    INSERT INTO dbo.OrderItems(OrderId, ProductId, Quantity) VALUES (3, 4, 10); -- S432T5
    INSERT INTO dbo.OrderItems(OrderId, ProductId, Quantity) VALUES (4, 5, 5); -- F325D4
    INSERT INTO dbo.OrderItems(OrderId, ProductId, Quantity) VALUES (4, 3, 4); -- D325D4
    INSERT INTO dbo.OrderItems(OrderId, ProductId, Quantity) VALUES (5, 6, 20); -- G432G6
    INSERT INTO dbo.OrderItems(OrderId, ProductId, Quantity) VALUES (5, 7, 20); -- H542F5
    INSERT INTO dbo.OrderItems(OrderId, ProductId, Quantity) VALUES (6, 1, 2); -- А112Т4
    INSERT INTO dbo.OrderItems(OrderId, ProductId, Quantity) VALUES (6, 2, 2); -- G843H5
    INSERT INTO dbo.OrderItems(OrderId, ProductId, Quantity) VALUES (7, 8, 3); -- C346F5
    INSERT INTO dbo.OrderItems(OrderId, ProductId, Quantity) VALUES (7, 9, 3); -- F256G6
    INSERT INTO dbo.OrderItems(OrderId, ProductId, Quantity) VALUES (8, 5, 1); -- F325D4
    INSERT INTO dbo.OrderItems(OrderId, ProductId, Quantity) VALUES (8, 6, 1); -- G432G6
    INSERT INTO dbo.OrderItems(OrderId, ProductId, Quantity) VALUES (9, 10, 5); -- J532V5
    INSERT INTO dbo.OrderItems(OrderId, ProductId, Quantity) VALUES (9, 9, 1); -- F256G6
    INSERT INTO dbo.OrderItems(OrderId, ProductId, Quantity) VALUES (10, 9, 5); -- F256G6
    INSERT INTO dbo.OrderItems(OrderId, ProductId, Quantity) VALUES (10, 10, 5); -- J532V5
    -- Контроль количества и обязательных импортированных сущностей.
    IF (SELECT COUNT(*) FROM dbo.Products) <> 10
        RAISERROR(N'Ошибка импорта Products', 16, 1);
    IF (SELECT COUNT(*) FROM dbo.Users) <> 10
        RAISERROR(N'Ошибка импорта Users', 16, 1);
    IF (SELECT COUNT(*) FROM dbo.PickupPoints) <> 36
        RAISERROR(N'Ошибка импорта PickupPoints', 16, 1);
    IF (SELECT COUNT(*) FROM dbo.Orders) <> 10
        RAISERROR(N'Ошибка импорта Orders', 16, 1);
    IF (SELECT COUNT(*) FROM dbo.OrderItems) <> 20
        RAISERROR(N'Ошибка импорта OrderItems', 16, 1);
    IF (SELECT COUNT(*) FROM dbo.Orders WHERE OrderDate IS NULL) <> 1
        RAISERROR(N'Неверное количество проблемных дат', 16, 1);

        COMMIT TRANSACTION;
        PRINT N'База Bicycles готова.';
    END;
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0
        ROLLBACK TRANSACTION;

    DECLARE @ErrorNumber INT = ERROR_NUMBER();
    DECLARE @ErrorLine INT = ERROR_LINE();
    DECLARE @ErrorMessage NVARCHAR(2048) = ERROR_MESSAGE();
    RAISERROR(N'Настройка Bicycles прервана. Ошибка %d, строка %d: %s',
              16, 1, @ErrorNumber, @ErrorLine, @ErrorMessage);
    RETURN;
END CATCH;

SELECT t.name AS [Таблица], SUM(p.rows) AS [Строк]
FROM sys.tables AS t
JOIN sys.partitions AS p ON p.object_id = t.object_id AND p.index_id IN (0, 1)
WHERE t.is_ms_shipped = 0 AND t.name <> N'sysdiagrams'
GROUP BY t.name
ORDER BY t.name;
