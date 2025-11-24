CREATE DATABASE ECommerceDB;
GO

USE ECommerceDB;
GO

-- Tạo bảng Role
CREATE TABLE Roles (
    RoleID INT PRIMARY KEY IDENTITY(1,1),
    RoleName NVARCHAR(50) NOT NULL UNIQUE,
    Description NVARCHAR(200)
);

-- Tạo bảng Account
CREATE TABLE Accounts (
    AccountID INT PRIMARY KEY IDENTITY(1,1),
    Username NVARCHAR(50) NOT NULL UNIQUE,
    PasswordHash NVARCHAR(256) NOT NULL,
    Email NVARCHAR(100) NOT NULL UNIQUE,
    FullName NVARCHAR(100),
    RoleID INT NOT NULL,
    CreatedAt DATETIME DEFAULT GETDATE(),
    IsActive BIT DEFAULT 1,
    FOREIGN KEY (RoleID) REFERENCES Roles(RoleID)
);

-- Tạo bảng Category
CREATE TABLE Categories (
    CategoryID INT PRIMARY KEY IDENTITY(1,1),
    CategoryName NVARCHAR(50) NOT NULL,
    Description NVARCHAR(200)
);

-- Tạo bảng Product
CREATE TABLE Products (
    ProductID INT PRIMARY KEY IDENTITY(1,1),
    CategoryID INT NOT NULL,
    ProductName NVARCHAR(100) NOT NULL,
	ImageUrl NVARCHAR(255) NOT NULL,
    Description NVARCHAR(500),
    Price DECIMAL(18,2) NOT NULL,
    StockQuantity INT NOT NULL,
    CreatedAt DATETIME DEFAULT GETDATE(),
    FOREIGN KEY (CategoryID) REFERENCES Categories(CategoryID)
);

-- Tạo bảng Order
CREATE TABLE Orders (
    OrderID INT PRIMARY KEY IDENTITY(1,1),
    AccountID INT NOT NULL,
    OrderDate DATETIME DEFAULT GETDATE(),
    TotalAmount DECIMAL(18,2) NOT NULL,
    Status NVARCHAR(50) DEFAULT 'Pending',
    FOREIGN KEY (AccountID) REFERENCES Accounts(AccountID)
);

-- Tạo bảng OrderDetail để lưu chi tiết đơn hàng
CREATE TABLE OrderDetails (
    OrderDetailID INT PRIMARY KEY IDENTITY(1,1),
    OrderID INT NOT NULL,
    ProductID INT NOT NULL,
    Quantity INT NOT NULL,
    UnitPrice DECIMAL(18,2) NOT NULL,
    FOREIGN KEY (OrderID) REFERENCES Orders(OrderID),
    FOREIGN KEY (ProductID) REFERENCES Products(ProductID)
);

-- Chèn dữ liệu mẫu vào bảng Role
INSERT INTO Roles (RoleName, Description)
VALUES 
    ('Admin', 'Administrator with full access'),
    ('User', 'Regular user with limited access');

-- Chèn dữ liệu mẫu vào bảng Account
INSERT INTO Accounts (Username, PasswordHash, Email, FullName, RoleID, IsActive)
VALUES 
    ('admin', '$2y$08$T5PaI.nElwPE7cTOLHaLI.C2OI820hiu78VtOErfnM87oO8Yx9KCi', 'admin1@gmail.com', 'Admin', 1, 1),
    ('user1', '$2y$08$N5Z/w39k6lfYngqJWsvCW.7Adu876SA3zMb/vozSmlRU5jXaFXu6a', 'user1@example.com', 'Nguyen Van A', 2, 1),
    ('user2', '$2y$08$z..LrdSppJ1CqVWOlgz8leNYv1Zho7fQhGx12of4GLAOp8bIOPjly', 'user2@example.com', 'Tran Thi B', 2, 1);

-- Chèn dữ liệu mẫu vào bảng Category
INSERT INTO Categories (CategoryName, Description)
VALUES 
    ('Màn hình', 'bàn phím'),
    ('PC', 'pc'),
	('Laptop', 'laptop'),
	('Chuột', 'chuột'),
	('Bàn phím', 'bàn phím');

-- Chèn dữ liệu mẫu vào bảng Product
INSERT INTO Products (CategoryID, ProductName, ImageUrl, Description, Price, StockQuantity)
VALUES 
    (1, 'Màn hình ViewSonic VA2215-H', 'https://product.hstatic.net/200000722513/product/viewsonic_va2215-h_gearvn_032d5d53effc48a2887c2879e6bc5cff_dec3d4588289443ca5c2a2b5ce995e02_master.jpg', '22" 100Hz FHD', 1590000, 10),
    (1, 'Màn hình Asus TUF GAMING VG259Q3A', 'https://product.hstatic.net/200000722513/product/asus_vg259q3a_gearvn_0157239e435843259bd118fab6ab39da_master.jpg', '25" Fast IPS 180Hz Gsync chuyên game', 3090000, 50),
    (1, 'Màn hình ASUS VY249HGR', 'https://product.hstatic.net/200000722513/product/asus_vy249hgr_120hz_gearvn_3b944fdc15e449968d9ba0739aaea352_master.jpg', '24" IPS 120Hz viền mỏng', 2390000, 20),
	(2, 'PC GVN Intel i7-14700F/ VGA RTX 5060', 'https://product.hstatic.net/200000722513/product/smart_5f512d33804f42a980a0997f3ef5b007_master.png', 'HDD Có thể tùy chọn Nâng cấp', 34790000, 1),
	(2, 'PC GVN x MSI PROJECT ZERO WHITE', 'https://product.hstatic.net/200000722513/product/artboard_2_e6aeb76ab97048a0b9514f5e7da18853_master.png', 'Intel i5-14400F/ VGA RTX 5060', 30990000, 5),
	(2, 'PC GVN x Corsair iCUE', 'https://product.hstatic.net/200000722513/product/pc_gvn_-_4060__case_corsair_-_black__-_3_7b41111b4bb546a09727370725327f2f_master.png', 'Intel i5-14400F/ VGA RTX 5060', 26990000, 12),
	(3, 'Laptop gaming Acer Nitro Lite', 'https://product.hstatic.net/200000722513/product/acer-gaming-nitro-lite-16-nl16-7_b9c923301cac40ec96fdf625748b97ff_master.png', '16 NL16 71G 71UJ', 23490000, 16),
	(3, 'Laptop gaming Acer Nitro V ANV16 41 R36Y', 'https://product.hstatic.net/200000722513/product/ava_5cf8182eaaa84d0bb59110b4bd55f03a_master.png', 'Card đồ họa NVIDIA® GeForce RTX™ 4050 with 6 GB of dedicated GDDR6 VRAM', 27990000, 25),
	(3, 'Laptop gaming Lenovo LOQ 15IAX9E 83LK0079VN', 'https://product.hstatic.net/200000722513/product/ava_d4425b2bbd314fb09c178ed716c36c37_master.png', 'Card đồ họa	NVIDIA® GeForce RTX™ 3050 6GB GDDR6, Boost Clock 1432MHz, TGP 65W, 142 AI TOPS', 18790000, 11),
	(4, 'Chuột ASUS ROG Strix Impact III Wireless', 'https://product.hstatic.net/200000722513/product/impact-iii-wireless-1_b43da959481841769eb1899d9ce1e32e_1024x1024_thumb_56af8e8918cb40a48d3b2c92ec9e0139_master.jpg', 'Kết nối Bluetooth 5.1 RF 2.4GHz', 1090000, 55),
	(4, 'Chuột Gaming Asus TUF M4 Wireless', 'https://product.hstatic.net/200000722513/product/tuf-gaming-m4-wireless-02_56fe3b15890748738508eb07f20c43c5_large_thumb_d7bfc6df9d2d4aeb9fc22906a8fee7ae_master.jpg', 'Kết nối Wireless Bluetooth 5.1', 710000, 20),
	(4, 'Chuột Logitech G102 LightSync Black', 'https://product.hstatic.net/200000722513/product/logitech-g102-lightsync-rgb-black-1_bf4f5774229c4a0f81b8e8a2feebe4d8_aeb4ae49ee844c3e9d315883d4e482d4_master.jpg', 'Độ nhạy có thể tùy chỉnh từ 200 - 8.000 DPI', 405000, 89),
	(5, 'Bàn phím Keychron Q3M-P3 Shell White Brown Switch', 'https://product.hstatic.net/200000722513/product/download_b2d91e7ef7ba4452bf909d5fedaa3566_master.png', 'Cổng kết nối	Wireless 2.4 GHz / Bluetooth 5.1 / Type-C', 5390000, 7),
	(5, 'Bàn phím cơ IQUNIX A80 Explorer Wireless RGB Cherry Brown', 'https://product.hstatic.net/200000722513/product/yboardbestgamingkeyboards_1_1800x1800_2381151363d041888157ace7ad61b680_5016009afe3440cbb30589e97f2fdf35_master.jpg', 'Kết nối Bluetooth 5.0 / 2.4GHz / USB Type-C', 4450000, 2),
	(5, 'Bàn phím cơ FL-Esports CMK98SAM 3 Mode Wireless Metal Heart Kailh Jellyfish switch', 'https://product.hstatic.net/200000722513/product/phim_c5f6dab3814d4348b07615084e883df6_221eeb88c59443eeafc5c421785f571a_6fb320cbb75b4921a7a5a26405b04c13_master.png', 'Kết nối USB, Bluetooth, 2.4G', 3899000, 2);
-- Chèn dữ liệu mẫu vào bảng Order
INSERT INTO Orders (AccountID, TotalAmount, Status)
VALUES 
    (2, 3090000, 'Completed'),
    (3, 1590000, 'Pending');

-- Chèn dữ liệu mẫu vào bảng OrderDetail
INSERT INTO OrderDetails (OrderID, ProductID, Quantity, UnitPrice)
VALUES 
    (1, 1, 1, 23490000),
    (1, 3, 1, 26990000),
    (2, 3, 1, 2390000);

SELECT * FROM Products
SELECT * FROM Accounts

