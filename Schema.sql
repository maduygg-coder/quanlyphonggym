CREATE TABLE [GoiTap] (
    [Id] int NOT NULL IDENTITY,
    [Ten] nvarchar(450) NULL,
    [Thang] int NOT NULL,
    [Gia] bigint NOT NULL,
    [DangBan] bit NOT NULL,
    CONSTRAINT [PK_GoiTap] PRIMARY KEY ([Id])
);
GO


CREATE TABLE [HoiVien] (
    [Id] int NOT NULL IDENTITY,
    [HoTen] nvarchar(max) NULL,
    [SoDT] nvarchar(450) NULL,
    [NgaySinh] datetime2 NOT NULL,
    [DiaChi] nvarchar(max) NULL,
    CONSTRAINT [PK_HoiVien] PRIMARY KEY ([Id])
);
GO


CREATE TABLE [TaiKhoan] (
    [Id] int NOT NULL IDENTITY,
    [Ten] nvarchar(450) NULL,
    [Salt] varbinary(max) NULL,
    [Hash] varbinary(max) NULL,
    [VaiTro] nvarchar(max) NULL,
    CONSTRAINT [PK_TaiKhoan] PRIMARY KEY ([Id])
);
GO


CREATE TABLE [DangKy] (
    [Id] int NOT NULL IDENTITY,
    [HoiVienId] int NOT NULL,
    [GoiTapId] int NOT NULL,
    [TenGoi] nvarchar(max) NULL,
    [BatDau] datetime2 NOT NULL,
    [HetHan] datetime2 NOT NULL,
    CONSTRAINT [PK_DangKy] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_DangKy_GoiTap_GoiTapId] FOREIGN KEY ([GoiTapId]) REFERENCES [GoiTap] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_DangKy_HoiVien_HoiVienId] FOREIGN KEY ([HoiVienId]) REFERENCES [HoiVien] ([Id]) ON DELETE NO ACTION
);
GO


CREATE TABLE [HoaDon] (
    [Id] int NOT NULL IDENTITY,
    [DangKyId] int NOT NULL,
    [NgayThu] datetime2 NOT NULL,
    [SoTien] bigint NOT NULL,
    CONSTRAINT [PK_HoaDon] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_HoaDon_DangKy_DangKyId] FOREIGN KEY ([DangKyId]) REFERENCES [DangKy] ([Id]) ON DELETE NO ACTION
);
GO


CREATE INDEX [IX_DangKy_GoiTapId] ON [DangKy] ([GoiTapId]);
GO


CREATE INDEX [IX_DangKy_HoiVienId] ON [DangKy] ([HoiVienId]);
GO


CREATE UNIQUE INDEX [IX_GoiTap_Ten] ON [GoiTap] ([Ten]) WHERE [Ten] IS NOT NULL;
GO


CREATE UNIQUE INDEX [IX_HoaDon_DangKyId] ON [HoaDon] ([DangKyId]);
GO


CREATE UNIQUE INDEX [IX_HoiVien_SoDT] ON [HoiVien] ([SoDT]) WHERE [SoDT] IS NOT NULL;
GO


CREATE UNIQUE INDEX [IX_TaiKhoan_Ten] ON [TaiKhoan] ([Ten]) WHERE [Ten] IS NOT NULL;
GO


