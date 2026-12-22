-- Run after Database_OriERP.sql (fresh) or Update_OriERP.sql (existing).
USE [OriERP];
GO
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;
GO
IF COL_LENGTH('dbo.PhieuThue','DaGiao') IS NULL
    ALTER TABLE dbo.PhieuThue ADD DaGiao bit NOT NULL CONSTRAINT DF_PhieuThue_DaGiao DEFAULT 1,
        PhienBanGiaoDich rowversion;
IF COL_LENGTH('dbo.AoDai_Size','DuKienGiatXong') IS NULL
    ALTER TABLE dbo.AoDai_Size ADD DuKienGiatXong datetime2(0) NULL;

IF OBJECT_ID('dbo.GiaoDichTien','U') IS NULL
BEGIN
    CREATE TABLE dbo.GiaoDichTien (
        GiaoDichID bigint IDENTITY PRIMARY KEY,
        PhieuThueID int NOT NULL REFERENCES dbo.PhieuThue(PhieuThueID),
        Loai varchar(8) NOT NULL CHECK (Loai IN ('COC','THU','HOAN')),
        SoTien decimal(18,0) NOT NULL CHECK (SoTien > 0),
        ThoiGian datetime2(0) NOT NULL DEFAULT SYSDATETIME(),
        NguoiThucHien nvarchar(128) NOT NULL DEFAULT ORIGINAL_LOGIN(),
        CONSTRAINT UQ_GiaoDichTien UNIQUE (PhieuThueID,Loai)
    );
    CREATE INDEX IX_GiaoDichTien_ThoiGian ON dbo.GiaoDichTien(ThoiGian,GiaoDichID);
END;

IF OBJECT_ID('dbo.ChiTietTraAo','U') IS NULL
BEGIN
    CREATE TABLE dbo.ChiTietTraAo (
        TraAoID bigint IDENTITY PRIMARY KEY,
        ChiTietID int NOT NULL REFERENCES dbo.ChiTietPhieuThue(ChiTietID),
        TraBinhThuong int NOT NULL CHECK (TraBinhThuong>=0),
        Mat int NOT NULL CHECK (Mat>=0),
        Hong int NOT NULL CHECK (Hong>=0),
        PhiHongMat decimal(18,0) NOT NULL CHECK (PhiHongMat>=0),
        GhiChu nvarchar(200) NOT NULL,
        NgayTra datetime2(0) NOT NULL,
        NguoiThucHien nvarchar(128) NOT NULL DEFAULT ORIGINAL_LOGIN()
    );
    CREATE INDEX IX_ChiTietTraAo_ChiTiet ON dbo.ChiTietTraAo(ChiTietID);
END;
GO
CREATE OR ALTER TRIGGER dbo.TR_PhieuThue_GiaoDichTien ON dbo.PhieuThue AFTER INSERT, UPDATE AS
BEGIN
    SET NOCOUNT ON;
    INSERT dbo.GiaoDichTien (PhieuThueID,Loai,SoTien)
    SELECT i.PhieuThueID,m.Loai,m.SoTien
    FROM inserted i LEFT JOIN deleted d ON d.PhieuThueID=i.PhieuThueID
    CROSS APPLY (VALUES
        ('COC', CASE WHEN d.PhieuThueID IS NULL THEN i.TienCoc END),
        ('THU', CASE WHEN d.TrangThai=0 AND i.TrangThai=1
                     THEN i.TongTienThue+i.PhiPhat-i.TienCoc END),
        ('HOAN', CASE WHEN d.TrangThai=0 AND i.TrangThai=2 THEN i.TienCoc
                     WHEN d.TrangThai=0 AND i.TrangThai=1 THEN i.TienCoc-i.TongTienThue-i.PhiPhat END)
    ) m(Loai,SoTien)
    WHERE m.SoTien>0;
END;
GO
CREATE OR ALTER VIEW dbo.vDongTien AS
SELECT t.GiaoDichID,p.MaPhieu,t.Loai,t.SoTien,t.ThoiGian,t.NguoiThucHien
FROM dbo.GiaoDichTien t JOIN dbo.PhieuThue p ON p.PhieuThueID=t.PhieuThueID;
GO
CREATE OR ALTER VIEW dbo.vDongThueTheoLich AS
SELECT c.ChiTietID,c.PhieuThueID,c.AoDaiID,c.SizeCode,c.DonGiaThue,c.SoLuong,
       c.SoLuong-COALESCE(r.SoLuong,0) AS ConLai, COALESCE(r.Phi,0) AS PhiHongMat
FROM dbo.ChiTietPhieuThue c
OUTER APPLY (
    SELECT SUM(t.TraBinhThuong+t.Mat+t.Hong) AS SoLuong,SUM(t.PhiHongMat) AS Phi
    FROM dbo.ChiTietTraAo t WHERE t.ChiTietID=c.ChiTietID
) r;
GO
-- Khoảng thời gian là [bắt đầu, kết thúc). Khoảng giặt dự kiến là 24 giờ.
CREATE OR ALTER FUNCTION dbo.KhaDungTheoLich(
    @BatDau datetime2(0), @HanTra datetime2(0), @BayGio datetime2(0), @BoQuaPhieu int
)
RETURNS TABLE AS RETURN
WITH Moc AS (
    SELECT CASE WHEN @BatDau<@BayGio THEN @BayGio ELSE @BatDau END AS Tu,
           DATEADD(day,1,IIF(@HanTra>='9999-12-30',CONVERT(datetime2(0),'9999-12-30'),@HanTra)) AS Den,
           CONVERT(datetime2(0),'9999-12-31') AS VoHan
), NhuCau AS (
    SELECT c.AoDaiID,c.SizeCode,
           CASE WHEN p.DaGiao=1 OR p.NgayThue<m.Tu THEN m.Tu ELSE p.NgayThue END AS Tu,
           CASE WHEN p.NgayTraDuKien<@BayGio OR p.NgayTraDuKien>='9999-12-30'
                THEN m.VoHan ELSE DATEADD(day,1,p.NgayTraDuKien) END AS Den,
           CONVERT(bigint,c.ConLai) AS SoLuong
    FROM dbo.vDongThueTheoLich c JOIN dbo.PhieuThue p ON p.PhieuThueID=c.PhieuThueID
    CROSS JOIN Moc m
    WHERE p.TrangThai=0 AND p.PhieuThueID<>@BoQuaPhieu AND c.ConLai>0
      AND (p.DaGiao=1 OR p.NgayTraDuKien>=@BayGio)
    UNION ALL
    SELECT s.AoDaiID,s.SizeCode,m.Tu,
           CASE WHEN s.DuKienGiatXong>@BayGio THEN s.DuKienGiatXong ELSE m.VoHan END,
           CONVERT(bigint,s.DangGiat)
    FROM dbo.AoDai_Size s CROSS JOIN Moc m WHERE s.DangGiat>0
), BienDong AS (
    SELECT n.AoDaiID,n.SizeCode,v.ThoiDiem,SUM(v.ThayDoi) AS ThayDoi
    FROM NhuCau n CROSS JOIN Moc m
    CROSS APPLY (VALUES (n.Tu,n.SoLuong),(n.Den,-n.SoLuong)) v(ThoiDiem,ThayDoi)
    WHERE n.Tu<m.Den AND n.Den>m.Tu AND v.ThoiDiem<m.Den
    GROUP BY n.AoDaiID,n.SizeCode,v.ThoiDiem
), SuDung AS (
    SELECT AoDaiID,SizeCode,SUM(ThayDoi) OVER(PARTITION BY AoDaiID,SizeCode ORDER BY ThoiDiem ROWS UNBOUNDED PRECEDING) AS SoLuong
    FROM BienDong
), Dinh AS (
    SELECT AoDaiID,SizeCode,MAX(SoLuong) AS SoLuong FROM SuDung GROUP BY AoDaiID,SizeCode
)
SELECT s.AoDaiID,s.SizeCode,s.MaAo,s.GiaThue,s.SortOrder,s.KhaDung AS TonHienTai,
       CONVERT(int,CASE WHEN s.TongSoLuong<COALESCE(d.SoLuong,0) THEN 0 ELSE s.TongSoLuong-COALESCE(d.SoLuong,0) END) AS KhaDung
FROM dbo.vKichCo s LEFT JOIN Dinh d ON d.AoDaiID=s.AoDaiID AND d.SizeCode=s.SizeCode;
GO
CREATE OR ALTER PROCEDURE dbo.XemTonTheoLich
    @NgayThue datetime2(0), @HanTra datetime2(0), @DatTruoc bit, @AoDaiID int=NULL
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @now datetime2(0)=SYSDATETIME();
    SELECT l.AoDaiID,l.MaAo,l.SizeCode,l.GiaThue,
           CASE WHEN @DatTruoc=0 AND l.TonHienTai<l.KhaDung THEN l.TonHienTai ELSE l.KhaDung END AS KhaDung,
           a.HinhAnhPath
    FROM dbo.KhaDungTheoLich(@NgayThue,@HanTra,@now,0) l
    JOIN dbo.AoDai a ON a.AoDaiID=l.AoDaiID
    WHERE (@AoDaiID IS NULL OR @AoDaiID=l.AoDaiID)
    ORDER BY l.MaAo,l.SortOrder;
END;
GO
CREATE OR ALTER VIEW dbo.vPhieuThue AS
SELECT p.PhieuThueID,p.MaPhieu,k.HoTen,p.CCCD,p.NgayThue,p.NgayTraDuKien,p.NgayTraThucTe,
       p.TienCoc,p.TongTienThue,p.PhiPhat,
       CONVERT(tinyint,CASE WHEN p.TrangThai=0 AND p.DaGiao=0 THEN 3 ELSE p.TrangThai END) AS TrangThai,
       p.SoKyTinhTien,p.PhienBanGiaoDich,COALESCE(f.Phi,0) AS PhiHongMat,
       p.TongTienThue+CASE WHEN p.TrangThai=0 THEN COALESCE(f.Phi,0) ELSE p.PhiPhat END-p.TienCoc AS SoTienConLai
FROM dbo.PhieuThue p JOIN dbo.KhachHang k ON k.CCCD=p.CCCD
OUTER APPLY (SELECT SUM(c.PhiHongMat) AS Phi FROM dbo.vDongThueTheoLich c WHERE c.PhieuThueID=p.PhieuThueID) f;
GO
CREATE OR ALTER PROCEDURE dbo.GiaoAoDaDat @PhieuThueID int,@PhienBan binary(8)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    BEGIN TRAN;
    EXEC dbo.KhoaNghiepVu;
    DECLARE @start datetime2(0),@due datetime2(0),@now datetime2(0)=SYSDATETIME();
    SELECT @start=NgayThue,@due=NgayTraDuKien FROM dbo.PhieuThue
    WHERE PhieuThueID=@PhieuThueID AND TrangThai=0 AND DaGiao=0 AND PhienBanGiaoDich=@PhienBan;
    IF @due IS NULL THROW 51101,N'Phiếu đã thay đổi. Vui lòng làm mới danh sách.',1;
    IF @start>@now THROW 51116,N'Chưa đến giờ giao áo theo phiếu đặt.',1;
    IF @due<@now THROW 51102,N'Hạn trả đã qua. Đổi hạn trả trước khi giao áo.',1;
    IF EXISTS (
        SELECT 1 FROM dbo.ChiTietPhieuThue c LEFT JOIN dbo.KhaDungTheoLich(@now,@due,@now,@PhieuThueID) l
        ON l.AoDaiID=c.AoDaiID AND l.SizeCode=c.SizeCode
        WHERE c.PhieuThueID=@PhieuThueID AND (l.AoDaiID IS NULL OR l.TonHienTai<c.SoLuong OR l.KhaDung<c.SoLuong)
    ) THROW 51103,N'Hiện chưa đủ áo để giao hoặc giao sớm sẽ trùng lịch.',1;
    UPDATE dbo.PhieuThue SET DaGiao=1 WHERE PhieuThueID=@PhieuThueID;
    UPDATE s SET DangThue=s.DangThue+c.SoLuong
    FROM dbo.AoDai_Size s JOIN dbo.ChiTietPhieuThue c ON c.AoDaiID=s.AoDaiID AND c.SizeCode=s.SizeCode
    WHERE c.PhieuThueID=@PhieuThueID;
    COMMIT;
END;
GO
CREATE OR ALTER PROCEDURE dbo.DocDongTraAo @PhieuThueID int
AS
BEGIN
    SET NOCOUNT ON;
    SELECT c.ChiTietID,a.MaAo,c.SizeCode,c.ConLai,
           COALESCE(c.PhiHongMat,0) AS PhiDaGhi
    FROM dbo.vDongThueTheoLich c JOIN dbo.AoDai a ON a.AoDaiID=c.AoDaiID
    JOIN dbo.DM_Size s ON s.SizeCode=c.SizeCode
    WHERE c.PhieuThueID=@PhieuThueID ORDER BY a.MaAo,s.SortOrder;
END;
GO
CREATE OR ALTER PROCEDURE dbo.DocLichSuTraAo @PhieuThueID int
AS
BEGIN
    SET NOCOUNT ON;
    SELECT t.NgayTra,a.MaAo,c.SizeCode,t.TraBinhThuong,t.Mat,t.Hong,t.PhiHongMat,t.GhiChu
    FROM dbo.ChiTietTraAo t JOIN dbo.ChiTietPhieuThue c ON c.ChiTietID=t.ChiTietID
    JOIN dbo.AoDai a ON a.AoDaiID=c.AoDaiID
    WHERE c.PhieuThueID=@PhieuThueID ORDER BY t.NgayTra DESC,t.TraAoID DESC;
END;
GO
CREATE OR ALTER PROCEDURE dbo.NhanTraAo
    @PhieuThueID int,@PhienBan binary(8),@NgayTra datetime2(0),
    @PhiTre decimal(18,0),@SoDuXacNhan decimal(19,0)=NULL,@ChiTiet nvarchar(max)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    DECLARE @count TABLE (
        ChiTietID int PRIMARY KEY, TraBinhThuong int NOT NULL CHECK(TraBinhThuong>=0),
        Mat int NOT NULL CHECK(Mat>=0), Hong int NOT NULL CHECK(Hong>=0),
        PhiHongMat decimal(18,0) NOT NULL CHECK(PhiHongMat>=0), GhiChu nvarchar(200) NOT NULL
    );
    INSERT @count SELECT ChiTietID,TraBinhThuong,Mat,Hong,PhiHongMat,COALESCE(GhiChu,N'')
    FROM OPENJSON(@ChiTiet) WITH(ChiTietID int,TraBinhThuong int,Mat int,Hong int,PhiHongMat decimal(18,0),GhiChu nvarchar(200));
    IF NOT EXISTS(SELECT 1 FROM @count) OR EXISTS (
        SELECT 1 FROM @count WHERE CONVERT(bigint,TraBinhThuong)+Mat+Hong=0
          OR (CONVERT(bigint,Mat)+Hong=0 AND PhiHongMat>0)
          OR (CONVERT(bigint,Mat)+Hong>0 AND LEN(LTRIM(RTRIM(GhiChu)))=0)
    ) THROW 51104,N'Kiểm tra số lượng, phí và lý do trên từng dòng trả.',1;
    BEGIN TRAN;
    EXEC dbo.KhoaNghiepVu;
    DECLARE @start datetime2(0),@fee decimal(38,0),@rent decimal(18,0),@deposit decimal(18,0),@now datetime2(0)=SYSDATETIME();
    SELECT @start=NgayThue,@rent=TongTienThue,@deposit=TienCoc FROM dbo.PhieuThue
    WHERE PhieuThueID=@PhieuThueID AND TrangThai=0 AND DaGiao=1 AND PhienBanGiaoDich=@PhienBan;
    IF @start IS NULL THROW 51101,N'Phiếu đã thay đổi. Vui lòng làm mới danh sách.',1;
    IF @NgayTra IS NULL OR @NgayTra<@start OR @NgayTra>@now OR @PhiTre IS NULL OR @PhiTre<0
        THROW 51105,N'Kiểm tra thời điểm trả và phí trả trễ.',1;
    IF EXISTS (
        SELECT 1 FROM @count r LEFT JOIN dbo.vDongThueTheoLich c
        ON c.ChiTietID=r.ChiTietID AND c.PhieuThueID=@PhieuThueID
        WHERE c.ChiTietID IS NULL OR CONVERT(bigint,r.TraBinhThuong)+r.Mat+r.Hong>c.ConLai
    ) THROW 51106,N'Số lượng trả vượt quá số áo còn trên phiếu.',1;
    IF EXISTS (
        SELECT 1 FROM dbo.ChiTietTraAo t JOIN dbo.ChiTietPhieuThue c ON c.ChiTietID=t.ChiTietID
        WHERE c.PhieuThueID=@PhieuThueID AND t.NgayTra>@NgayTra
    ) THROW 51107,N'Thời điểm trả phải từ lần trả trước trở đi.',1;
    INSERT dbo.ChiTietTraAo (ChiTietID,TraBinhThuong,Mat,Hong,PhiHongMat,GhiChu,NgayTra)
    SELECT ChiTietID,TraBinhThuong,Mat,Hong,PhiHongMat,GhiChu,@NgayTra FROM @count;
    UPDATE s SET DangThue=s.DangThue-r.TraBinhThuong-r.Mat-r.Hong,
        DangGiat=s.DangGiat+r.TraBinhThuong,TongSoLuong=s.TongSoLuong-r.Mat-r.Hong,
        DuKienGiatXong=CASE
            WHEN r.TraBinhThuong=0 THEN s.DuKienGiatXong
            WHEN s.DangGiat>0 AND s.DuKienGiatXong IS NULL THEN NULL
            ELSE DATEADD(day,1,@now) END
    FROM dbo.AoDai_Size s JOIN dbo.ChiTietPhieuThue c ON c.AoDaiID=s.AoDaiID AND c.SizeCode=s.SizeCode
    JOIN @count r ON r.ChiTietID=c.ChiTietID;
    SELECT @fee=COALESCE(SUM(PhiHongMat),0)+@PhiTre FROM dbo.vDongThueTheoLich WHERE PhieuThueID=@PhieuThueID;
    IF @fee+@rent>999999999999999999 THROW 51108,N'Tổng tiền phải thu vượt giới hạn.',1;
    IF EXISTS(SELECT 1 FROM dbo.vDongThueTheoLich WHERE PhieuThueID=@PhieuThueID AND ConLai>0)
    BEGIN
        IF @PhiTre<>0 OR @SoDuXacNhan IS NOT NULL THROW 51109,N'Chỉ quyết toán khi xử lý hết áo trên phiếu.',1;
        UPDATE dbo.PhieuThue SET DaGiao=DaGiao WHERE PhieuThueID=@PhieuThueID;
    END
    ELSE
    BEGIN
        IF @SoDuXacNhan IS NULL OR @SoDuXacNhan<>@rent+@fee-@deposit
            THROW 51110,N'Số tiền quyết toán đã thay đổi. Vui lòng kiểm tra lại.',1;
        UPDATE dbo.PhieuThue SET TrangThai=1,NgayTraThucTe=@NgayTra,PhiPhat=@fee WHERE PhieuThueID=@PhieuThueID;
    END;
    INSERT dbo.AuditLog (BangTacDong,MaBanGhi,HanhDong,NoiDungMoi)
    SELECT 'PhieuThue',MaPhieu,'RETURN',@ChiTiet FROM dbo.PhieuThue WHERE PhieuThueID=@PhieuThueID;
    COMMIT;
END;
GO
GRANT SELECT ON dbo.vDongTien TO OriERP_Operator;
GRANT EXECUTE ON dbo.XemTonTheoLich TO OriERP_Operator;
GRANT EXECUTE ON dbo.GiaoAoDaDat TO OriERP_Operator;
GRANT EXECUTE ON dbo.DocDongTraAo TO OriERP_Operator;
GRANT EXECUTE ON dbo.DocLichSuTraAo TO OriERP_Operator;
GRANT EXECUTE ON dbo.NhanTraAo TO OriERP_Operator;
GO
ALTER PROCEDURE dbo.TaoPhieuThue
    @CCCD varchar(12),@HoTen nvarchar(100),@SoDienThoai varchar(15),
    @MatTruoc nvarchar(500),@MatSau nvarchar(500),
    @NgayThue datetime2(0),@NgayTraDuKien datetime2(0),@TienCoc decimal(18,0),@RequestId uniqueidentifier,
    @ChiTiet nvarchar(max),@DatTruoc bit=0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    DECLARE @lines TABLE (AoDaiID int,SizeCode varchar(10),SoLuong int NOT NULL CHECK(SoLuong>0),
                         DonGiaThue decimal(18,0) NOT NULL CHECK(DonGiaThue>=0),PRIMARY KEY(AoDaiID,SizeCode));
    INSERT @lines SELECT AoDaiID,SizeCode,SoLuong,DonGiaThue FROM OPENJSON(@ChiTiet)
        WITH (AoDaiID int,SizeCode varchar(10),SoLuong int,DonGiaThue decimal(18,0));
    IF NOT EXISTS (SELECT 1 FROM @lines) THROW 51005,N'Cần chọn ít nhất một áo.',1;
    BEGIN TRAN;
    EXEC dbo.KhoaNghiepVu;
    IF EXISTS (SELECT 1 FROM dbo.PhieuThue WHERE RequestId=@RequestId)
    BEGIN
        SELECT MaPhieu FROM dbo.PhieuThue WHERE RequestId=@RequestId;
        COMMIT;
        RETURN;
    END;
    DECLARE @now datetime2(0)=SYSDATETIME();
    IF @NgayTraDuKien<@now OR (@DatTruoc=1 AND @NgayThue<=@now) OR (@DatTruoc=0 AND @NgayThue>@now)
        THROW 51111,N'Kiểm tra ngày thuê, hạn trả và tùy chọn đặt trước.',1;
    IF EXISTS (
        SELECT 1 FROM @lines l LEFT JOIN dbo.KhaDungTheoLich(@NgayThue,@NgayTraDuKien,@now,0) s
          ON s.AoDaiID=l.AoDaiID AND s.SizeCode=l.SizeCode
        WHERE s.AoDaiID IS NULL OR s.KhaDung<l.SoLuong OR s.GiaThue<>l.DonGiaThue
           OR (@DatTruoc=0 AND s.TonHienTai<l.SoLuong)
    ) THROW 51006,N'Giá thuê hoặc tồn theo lịch đã thay đổi. Vui lòng kiểm tra lại các dòng thuê.',1;
        DECLARE @periods int = dbo.SoKyThue24Gio(@NgayThue,@NgayTraDuKien);
    IF @periods IS NULL OR @periods=0 THROW 51012,N'Hạn trả phải từ thời điểm thuê.',1;
    DECLARE @base decimal(38,0) = (SELECT SUM(DonGiaThue*SoLuong) FROM @lines);
    IF @base > CONVERT(bigint,999999999999999999)/@periods
        THROW 51013,N'Tổng tiền thuê vượt giới hạn.',1;
    UPDATE dbo.KhachHang SET HoTen=@HoTen,SoDienThoai=@SoDienThoai,
           AnhCCCD_MatTruoc=COALESCE(@MatTruoc,AnhCCCD_MatTruoc),
           AnhCCCD_MatSau=COALESCE(@MatSau,AnhCCCD_MatSau)
        WHERE CCCD=@CCCD;
    IF @@ROWCOUNT=0 INSERT dbo.KhachHang VALUES (@CCCD,@HoTen,@SoDienThoai,@MatTruoc,@MatSau);
    INSERT dbo.PhieuThue (CCCD,NgayThue,NgayTraDuKien,TienCoc,TongTienThue,RequestId,SoKyTinhTien,DaGiao)
        VALUES (@CCCD,@NgayThue,@NgayTraDuKien,@TienCoc,@base*@periods,@RequestId,@periods,IIF(@DatTruoc=1,0,1));
    DECLARE @id int=CONVERT(int,SCOPE_IDENTITY());
    INSERT dbo.ChiTietPhieuThue (PhieuThueID,AoDaiID,SizeCode,SoLuong,DonGiaThue)
        SELECT @id,AoDaiID,SizeCode,SoLuong,DonGiaThue FROM @lines;
    IF @DatTruoc=0 UPDATE s SET DangThue=s.DangThue+l.SoLuong FROM dbo.AoDai_Size s
        JOIN @lines l ON l.AoDaiID=s.AoDaiID AND l.SizeCode=s.SizeCode;
    SELECT MaPhieu FROM dbo.PhieuThue WHERE PhieuThueID=@id;
    COMMIT;
END;
GO
ALTER PROCEDURE dbo.DoiHanTra @PhieuThueID int,@NgayTraDuKien datetime2(0) AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    BEGIN TRAN;
    EXEC dbo.KhoaNghiepVu;
    DECLARE @start datetime2(0), @periods int, @total decimal(18,0);
    SELECT @start=NgayThue,@periods=SoKyTinhTien,@total=TongTienThue
    FROM dbo.PhieuThue WHERE PhieuThueID=@PhieuThueID AND TrangThai=0;
    IF @start IS NULL THROW 51007,N'Phiếu không còn ở trạng thái đang thuê.',1;
    DECLARE @newPeriods int=dbo.SoKyThue24Gio(@start,@NgayTraDuKien);
    IF @newPeriods IS NULL OR @newPeriods=0 THROW 51012,N'Hạn trả phải từ thời điểm thuê.',1;
    DECLARE @now datetime2(0)=SYSDATETIME();
    IF @NgayTraDuKien<@now THROW 51111,N'Hạn trả mới phải từ thời điểm hiện tại.',1;
    IF EXISTS (
        SELECT 1 FROM dbo.vDongThueTheoLich c LEFT JOIN dbo.KhaDungTheoLich(@start,@NgayTraDuKien,@now,@PhieuThueID) s
          ON s.AoDaiID=c.AoDaiID AND s.SizeCode=c.SizeCode
        WHERE c.PhieuThueID=@PhieuThueID AND c.ConLai>0 AND (s.AoDaiID IS NULL OR s.KhaDung<c.ConLai)
    ) THROW 51112,N'Hạn trả mới bị trùng lịch giữ áo.',1;
    IF @periods IS NOT NULL
    BEGIN
        DECLARE @base bigint=CONVERT(bigint,@total)/@periods;
        IF @base > CONVERT(bigint,999999999999999999)/@newPeriods
            THROW 51013,N'Tổng tiền thuê vượt giới hạn.',1;
        SET @total=@base*@newPeriods;
        SET @periods=@newPeriods;
    END;
    UPDATE dbo.PhieuThue SET NgayTraDuKien=@NgayTraDuKien,TongTienThue=@total,SoKyTinhTien=@periods
    WHERE PhieuThueID=@PhieuThueID;
    COMMIT;
END;
GO
ALTER PROCEDURE dbo.DongPhieuThue
    @PhieuThueID int,@Huy bit,@NgayTraThucTe datetime2(0),@PhiPhat decimal(18,0),@ChuyenGiat bit = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    BEGIN TRAN;
    EXEC dbo.KhoaNghiepVu;
    DECLARE @daGiao bit;
    SELECT @daGiao=DaGiao FROM dbo.PhieuThue WHERE PhieuThueID=@PhieuThueID AND TrangThai=0;
    IF EXISTS (SELECT 1 FROM dbo.vDongThueTheoLich WHERE PhieuThueID=@PhieuThueID AND ConLai<SoLuong)
        THROW 51113,N'Phiếu đã có lần trả. Hãy xử lý số áo còn lại.',1;
    IF @Huy=0 AND @daGiao=0 THROW 51114,N'Chưa giao áo cho khách.',1;
    UPDATE dbo.PhieuThue
    SET TrangThai=CASE WHEN @Huy=1 THEN 2 ELSE 1 END,
        NgayTraThucTe=CASE WHEN @Huy=0 THEN @NgayTraThucTe END,
        PhiPhat=CASE WHEN @Huy=0 THEN @PhiPhat ELSE 0 END
    WHERE PhieuThueID=@PhieuThueID AND TrangThai=0;
    IF @@ROWCOUNT<>1 THROW 51007,N'Phiếu không còn ở trạng thái đang thuê.',1;
    SET @ChuyenGiat=CASE WHEN @Huy=0 THEN 1 ELSE 0 END;
    IF @daGiao=1 UPDATE s SET DangThue=s.DangThue-c.SoLuong,
        DangGiat=s.DangGiat+CASE WHEN @ChuyenGiat=1 THEN c.SoLuong ELSE 0 END
    FROM dbo.ChiTietPhieuThue c JOIN dbo.AoDai_Size s ON s.AoDaiID=c.AoDaiID AND s.SizeCode=c.SizeCode
    WHERE c.PhieuThueID=@PhieuThueID;
    IF @Huy=0 INSERT dbo.AuditLog (BangTacDong,MaBanGhi,HanhDong,NoiDungMoi)
        SELECT 'PhieuThue',p.MaPhieu,'RETURN',
          (SELECT p.NgayTraDuKien,p.NgayTraThucTe,p.PhiPhat,@ChuyenGiat AS ChuyenGiat
           FOR JSON PATH,WITHOUT_ARRAY_WRAPPER)
        FROM dbo.PhieuThue p WHERE p.PhieuThueID=@PhieuThueID;
    COMMIT;
END;
GO
ALTER PROCEDURE dbo.AnAoDai @AoDaiID int AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    BEGIN TRAN;
    EXEC dbo.KhoaNghiepVu;
    IF EXISTS (
        SELECT 1 FROM dbo.PhieuThue p JOIN dbo.ChiTietPhieuThue c ON c.PhieuThueID=p.PhieuThueID
        WHERE c.AoDaiID=@AoDaiID AND p.TrangThai=0 AND p.DaGiao=0
    ) THROW 51115,N'Mẫu áo đang có phiếu đặt trước.',1;
    IF EXISTS (SELECT 1 FROM dbo.AoDai_Size WHERE AoDaiID=@AoDaiID AND (DangThue>0 OR DangGiat>0))
        THROW 51004,N'Còn áo đang thuê hoặc đang giặt.',1;
    UPDATE dbo.AoDai SET IsDeleted=1 WHERE AoDaiID=@AoDaiID AND IsDeleted=0;
    IF @@ROWCOUNT<>1 THROW 51002,N'Mẫu áo không còn trong danh mục.',1;
    COMMIT;
END;
GO
ALTER PROCEDURE dbo.XongGiat @SizeID int,@SoLuong int AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    IF @SoLuong IS NULL OR @SoLuong<=0 THROW 51008,N'Số áo giặt xong phải lớn hơn 0.',1;
    BEGIN TRAN;
    EXEC dbo.KhoaNghiepVu;
    UPDATE dbo.AoDai_Size SET DangGiat=DangGiat-@SoLuong, DuKienGiatXong=IIF(DangGiat=@SoLuong,NULL,DuKienGiatXong) WHERE SizeID=@SizeID AND DangGiat>=@SoLuong;
    IF @@ROWCOUNT<>1 THROW 51009,N'Số áo đang giặt đã thay đổi. Vui lòng làm mới danh sách.',1;
    COMMIT;
END;
GO
COMMIT TRANSACTION;
GO
