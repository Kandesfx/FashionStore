-- Script tạo database eFashionStore (khớp với Web.config)
-- Chạy script này trong SQL Server Management Studio hoặc sqlcmd nếu chưa có database

USE master;
GO

IF DB_ID(N'eFashionStore') IS NULL
BEGIN
    CREATE DATABASE [eFashionStore];
    PRINT 'Database eFashionStore đã được tạo thành công!';
END
ELSE
BEGIN
    PRINT 'Database eFashionStore đã tồn tại, giữ nguyên dữ liệu hiện có.';
END
GO
