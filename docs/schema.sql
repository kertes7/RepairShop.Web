IF OBJECT_ID(N'[__EFMigrationsHistory]') IS NULL
BEGIN
    CREATE TABLE [__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
GO

CREATE TABLE [Clients] (
    [ClientId] int NOT NULL IDENTITY,
    [FullName] nvarchar(100) NOT NULL,
    [Phone] varchar(13) NOT NULL,
    [Email] nvarchar(100) NULL,
    [RegisteredAt] date NOT NULL DEFAULT (CAST(GETDATE() AS date)),
    CONSTRAINT [PK_Clients] PRIMARY KEY ([ClientId]),
    CONSTRAINT [CK_Clients_Phone] CHECK ([Phone] LIKE '+380[0-9][0-9][0-9][0-9][0-9][0-9][0-9][0-9][0-9]')
);
GO

CREATE TABLE [Masters] (
    [MasterId] int NOT NULL IDENTITY,
    [FullName] nvarchar(100) NOT NULL,
    [Specialization] nvarchar(30) NOT NULL,
    [Phone] varchar(13) NOT NULL,
    [HireDate] date NOT NULL,
    [CommissionPct] decimal(4,2) NOT NULL DEFAULT 20.0,
    [IsActive] bit NOT NULL DEFAULT CAST(1 AS bit),
    CONSTRAINT [PK_Masters] PRIMARY KEY ([MasterId]),
    CONSTRAINT [CK_Masters_Commission] CHECK ([CommissionPct] BETWEEN 0 AND 50),
    CONSTRAINT [CK_Masters_Specialization] CHECK ([Specialization] IN (N'смартфони', N'ноутбуки', N'побутова техніка', N'телевізори'))
);
GO

CREATE TABLE [Parts] (
    [PartId] int NOT NULL IDENTITY,
    [Name] nvarchar(100) NOT NULL,
    [Article] varchar(30) NOT NULL,
    [Price] decimal(10,2) NOT NULL,
    [StockQty] int NOT NULL,
    CONSTRAINT [PK_Parts] PRIMARY KEY ([PartId]),
    CONSTRAINT [CK_Parts_Price] CHECK ([Price] >= 0),
    CONSTRAINT [CK_Parts_Stock] CHECK ([StockQty] >= 0)
);
GO

CREATE TABLE [Services] (
    [ServiceId] int NOT NULL IDENTITY,
    [Name] nvarchar(100) NOT NULL,
    [BasePrice] decimal(10,2) NOT NULL,
    [DurationMinutes] int NOT NULL,
    CONSTRAINT [PK_Services] PRIMARY KEY ([ServiceId]),
    CONSTRAINT [CK_Services_Duration] CHECK ([DurationMinutes] > 0),
    CONSTRAINT [CK_Services_Price] CHECK ([BasePrice] > 0)
);
GO

CREATE TABLE [Devices] (
    [DeviceId] int NOT NULL IDENTITY,
    [ClientId] int NOT NULL,
    [DeviceType] nvarchar(30) NOT NULL,
    [Brand] nvarchar(50) NOT NULL,
    [Model] nvarchar(50) NOT NULL,
    [SerialNumber] varchar(40) NOT NULL,
    CONSTRAINT [PK_Devices] PRIMARY KEY ([DeviceId]),
    CONSTRAINT [CK_Devices_Type] CHECK ([DeviceType] IN (N'смартфон', N'ноутбук', N'планшет', N'телевізор', N'пральна машина', N'холодильник', N'мікрохвильова піч')),
    CONSTRAINT [FK_Devices_Clients_ClientId] FOREIGN KEY ([ClientId]) REFERENCES [Clients] ([ClientId]) ON DELETE NO ACTION
);
GO

CREATE TABLE [RepairOrders] (
    [OrderId] int NOT NULL IDENTITY,
    [DeviceId] int NOT NULL,
    [MasterId] int NULL,
    [ReceivedAt] datetime2(0) NOT NULL DEFAULT (SYSDATETIME()),
    [CompletedAt] datetime2(0) NULL,
    [IssueDescription] nvarchar(500) NOT NULL,
    [Status] nvarchar(20) NOT NULL DEFAULT N'прийнято',
    [WarrantyDays] int NOT NULL DEFAULT 30,
    CONSTRAINT [PK_RepairOrders] PRIMARY KEY ([OrderId]),
    CONSTRAINT [CK_RepairOrders_Dates] CHECK ([CompletedAt] IS NULL OR [CompletedAt] >= [ReceivedAt]),
    CONSTRAINT [CK_RepairOrders_Status] CHECK ([Status] IN (N'прийнято', N'діагностика', N'в роботі', N'очікує запчастини', N'готово', N'видано', N'скасовано')),
    CONSTRAINT [CK_RepairOrders_Warranty] CHECK ([WarrantyDays] BETWEEN 0 AND 365),
    CONSTRAINT [FK_RepairOrders_Devices_DeviceId] FOREIGN KEY ([DeviceId]) REFERENCES [Devices] ([DeviceId]) ON DELETE NO ACTION,
    CONSTRAINT [FK_RepairOrders_Masters_MasterId] FOREIGN KEY ([MasterId]) REFERENCES [Masters] ([MasterId]) ON DELETE SET NULL
);
GO

CREATE TABLE [OrderParts] (
    [OrderPartId] int NOT NULL IDENTITY,
    [OrderId] int NOT NULL,
    [PartId] int NOT NULL,
    [Quantity] int NOT NULL,
    [UnitPrice] decimal(10,2) NOT NULL,
    CONSTRAINT [PK_OrderParts] PRIMARY KEY ([OrderPartId]),
    CONSTRAINT [CK_OrderParts_Price] CHECK ([UnitPrice] >= 0),
    CONSTRAINT [CK_OrderParts_Qty] CHECK ([Quantity] > 0),
    CONSTRAINT [FK_OrderParts_Parts_PartId] FOREIGN KEY ([PartId]) REFERENCES [Parts] ([PartId]) ON DELETE NO ACTION,
    CONSTRAINT [FK_OrderParts_RepairOrders_OrderId] FOREIGN KEY ([OrderId]) REFERENCES [RepairOrders] ([OrderId]) ON DELETE CASCADE
);
GO

CREATE TABLE [OrderServices] (
    [OrderServiceId] int NOT NULL IDENTITY,
    [OrderId] int NOT NULL,
    [ServiceId] int NOT NULL,
    [Price] decimal(10,2) NOT NULL,
    [Quantity] int NOT NULL DEFAULT 1,
    CONSTRAINT [PK_OrderServices] PRIMARY KEY ([OrderServiceId]),
    CONSTRAINT [CK_OrderServices_Price] CHECK ([Price] >= 0),
    CONSTRAINT [CK_OrderServices_Qty] CHECK ([Quantity] > 0),
    CONSTRAINT [FK_OrderServices_RepairOrders_OrderId] FOREIGN KEY ([OrderId]) REFERENCES [RepairOrders] ([OrderId]) ON DELETE CASCADE,
    CONSTRAINT [FK_OrderServices_Services_ServiceId] FOREIGN KEY ([ServiceId]) REFERENCES [Services] ([ServiceId]) ON DELETE NO ACTION
);
GO

CREATE TABLE [Payments] (
    [PaymentId] int NOT NULL IDENTITY,
    [OrderId] int NOT NULL,
    [Amount] decimal(10,2) NOT NULL,
    [PaidAt] datetime2(0) NOT NULL DEFAULT (SYSDATETIME()),
    [Method] nvarchar(10) NOT NULL,
    CONSTRAINT [PK_Payments] PRIMARY KEY ([PaymentId]),
    CONSTRAINT [CK_Payments_Amount] CHECK ([Amount] > 0),
    CONSTRAINT [CK_Payments_Method] CHECK ([Method] IN (N'готівка', N'картка', N'переказ')),
    CONSTRAINT [FK_Payments_RepairOrders_OrderId] FOREIGN KEY ([OrderId]) REFERENCES [RepairOrders] ([OrderId]) ON DELETE NO ACTION
);
GO

CREATE UNIQUE INDEX [IX_Clients_Email] ON [Clients] ([Email]) WHERE [Email] IS NOT NULL;
GO

CREATE INDEX [IX_Clients_FullName] ON [Clients] ([FullName]);
GO

CREATE UNIQUE INDEX [IX_Clients_Phone] ON [Clients] ([Phone]);
GO

CREATE INDEX [IX_Devices_ClientId] ON [Devices] ([ClientId]);
GO

CREATE UNIQUE INDEX [IX_Devices_SerialNumber] ON [Devices] ([SerialNumber]);
GO

CREATE UNIQUE INDEX [IX_Masters_Phone] ON [Masters] ([Phone]);
GO

CREATE UNIQUE INDEX [IX_OrderParts_OrderId_PartId] ON [OrderParts] ([OrderId], [PartId]);
GO

CREATE INDEX [IX_OrderParts_PartId] ON [OrderParts] ([PartId]);
GO

CREATE UNIQUE INDEX [IX_OrderServices_OrderId_ServiceId] ON [OrderServices] ([OrderId], [ServiceId]);
GO

CREATE INDEX [IX_OrderServices_ServiceId] ON [OrderServices] ([ServiceId]);
GO

CREATE UNIQUE INDEX [IX_Parts_Article] ON [Parts] ([Article]);
GO

CREATE INDEX [IX_Payments_OrderId] ON [Payments] ([OrderId]);
GO

CREATE INDEX [IX_RepairOrders_DeviceId] ON [RepairOrders] ([DeviceId]);
GO

CREATE INDEX [IX_RepairOrders_MasterId] ON [RepairOrders] ([MasterId]);
GO

CREATE INDEX [IX_RepairOrders_Status_ReceivedAt] ON [RepairOrders] ([Status], [ReceivedAt]);
GO

CREATE UNIQUE INDEX [IX_Services_Name] ON [Services] ([Name]);
GO

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20261119154322_InitialCreate', N'8.0.11');
GO

COMMIT;
GO

