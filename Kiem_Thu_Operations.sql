-- Run with sqlcmd -b -f 65001 -d OriOpsCheck_<unique> against a NEW disposable test DB.
IF DB_NAME() NOT LIKE N'OriOpsCheck[_]%' OR EXISTS(SELECT 1 FROM dbo.PhieuThue)
    THROW 52000,N'Chỉ chạy kiểm thử trên cơ sở dữ liệu thử mới và trống.',1;
SET NOCOUNT ON;
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET ARITHABORT ON;
SET NUMERIC_ROUNDABORT OFF;
DECLARE @now datetime2(0)=DATEADD(minute,DATEDIFF(minute,'2000-01-01',SYSDATETIME()),CONVERT(datetime2(0),'2000-01-01'));
DECLARE @end datetime2(0)=DATEADD(day,1,@now);
IF dbo.SoKyThue24Gio(@now,@end)<>1
   OR dbo.SoKyThue24Gio(@now,DATEADD(minute,1,@end))<>2
   OR dbo.SoKyThue24Gio(@now,DATEADD(day,2,@now))<>2
   OR dbo.SoKyThue24Gio(@now,DATEADD(minute,2881,@now))<>3
   OR dbo.SoKyThue24Gio(@now,DATEADD(second,-1,@now))<>0
   THROW 52001,N'Sai các mốc tính giá thuê.',1;

DECLARE @sizes nvarchar(max)=N'[{"SizeCode":"S","SoLuong":3},{"SizeCode":"M","SoLuong":1},{"SizeCode":"L","SoLuong":0},{"SizeCode":"XL","SoLuong":0},{"SizeCode":"2XL","SoLuong":0},{"SizeCode":"3XL","SoLuong":0},{"SizeCode":"4XL","SoLuong":0},{"SizeCode":"5XL","SoLuong":0}]';
EXEC dbo.LuuAoDai NULL,NULL,100000,'2026-01-01',@sizes;
DECLARE @ao int=(SELECT AoDaiID FROM dbo.AoDai WHERE MaAo='ORI0001');
DECLARE @lines nvarchar(max)=(SELECT @ao AS AoDaiID,'S' AS SizeCode,3 AS SoLuong,100000 AS DonGiaThue FOR JSON PATH);
DECLARE @m nvarchar(max)=(SELECT @ao AS AoDaiID,'M' AS SizeCode,1 AS SoLuong,100000 AS DonGiaThue FOR JSON PATH);
DECLARE @id int,@version binary(8),@line int,@details nvarchar(max),@request uniqueidentifier=NEWID();

EXEC dbo.TaoPhieuThue '000000000001',N'Nguyễn Thị Ánh Tuyết',NULL,NULL,NULL,@now,@end,100000,@request,@lines;
EXEC dbo.TaoPhieuThue '000000000001',N'Nguyễn Thị Ánh Tuyết',NULL,NULL,NULL,@now,@end,100000,@request,@lines;
SELECT @id=PhieuThueID,@version=PhienBanGiaoDich FROM dbo.PhieuThue WHERE RequestId=@request;
SELECT @line=ChiTietID FROM dbo.ChiTietPhieuThue WHERE PhieuThueID=@id;
IF (SELECT COUNT(*) FROM dbo.PhieuThue)<>1 OR (SELECT COUNT(*) FROM dbo.GiaoDichTien)<>1
   THROW 52002,N'Phiếu hoặc cọc bị ghi trùng khi gửi lại.',1;
SET @details=(SELECT @line AS ChiTietID,1 AS TraBinhThuong,0 AS Mat,0 AS Hong,0 AS PhiHongMat,N'' AS GhiChu FOR JSON PATH);
EXEC dbo.NhanTraAo @id,@version,@now,0,NULL,@details;
IF NOT EXISTS(SELECT 1 FROM dbo.AoDai_Size WHERE AoDaiID=@ao AND SizeCode='S' AND DangThue=2 AND DangGiat=1)
   OR NOT EXISTS(SELECT 1 FROM dbo.vPhieuThue WHERE PhieuThueID=@id AND TrangThai=0)
   THROW 52003,N'Trả một phần không cập nhật đúng tồn hoặc trạng thái.',1;
BEGIN TRY
    EXEC dbo.NhanTraAo @id,@version,@now,0,NULL,@details;
    THROW 52004,N'Chấp nhận phiên bản phiếu cũ.',1;
END TRY
BEGIN CATCH
    IF XACT_STATE()<>0 ROLLBACK;
    IF ERROR_NUMBER()<>51101 THROW;
END CATCH;
SELECT @version=PhienBanGiaoDich FROM dbo.PhieuThue WHERE PhieuThueID=@id;
SET @details=(SELECT @line AS ChiTietID,0 AS TraBinhThuong,1 AS Mat,1 AS Hong,70000 AS PhiHongMat,N'Mất một áo, hỏng một áo' AS GhiChu FOR JSON PATH);
BEGIN TRY
    EXEC dbo.NhanTraAo @id,@version,@now,30000,299999,@details;
    THROW 52005,N'Chấp nhận số tiền quyết toán sai.',1;
END TRY
BEGIN CATCH
    IF XACT_STATE()<>0 ROLLBACK;
    IF ERROR_NUMBER()<>51110 THROW;
END CATCH;
EXEC dbo.NhanTraAo @id,@version,@now,30000,300000,@details;
IF NOT EXISTS(SELECT 1 FROM dbo.AoDai_Size WHERE AoDaiID=@ao AND SizeCode='S' AND TongSoLuong=1 AND DangThue=0 AND DangGiat=1)
   OR NOT EXISTS(SELECT 1 FROM dbo.vPhieuThue WHERE PhieuThueID=@id AND TrangThai=1 AND PhiPhat=100000)
   OR NOT EXISTS(SELECT 1 FROM dbo.GiaoDichTien WHERE PhieuThueID=@id AND Loai='THU' AND SoTien=300000)
   THROW 52006,N'Tồn kho hoặc thu thêm sai khi chốt phiếu.',1;

DECLARE @first datetime2(0)=DATEADD(day,2,@now),@last datetime2(0)=DATEADD(day,3,@now);
SET @request=NEWID();
EXEC dbo.TaoPhieuThue '000000000002',N'Khách thử',NULL,NULL,NULL,@first,@last,45000,@request,@m,1;
SELECT @id=PhieuThueID,@version=PhienBanGiaoDich FROM dbo.PhieuThue WHERE RequestId=@request;
IF NOT EXISTS(SELECT 1 FROM dbo.vPhieuThue WHERE PhieuThueID=@id AND TrangThai=3)
   OR NOT EXISTS(SELECT 1 FROM dbo.AoDai_Size WHERE AoDaiID=@ao AND SizeCode='M' AND DangThue=0)
    THROW 52007,N'Phiếu đặt trước bị tính vào áo đã giao.',1;
DECLARE @gap datetime2(0)=DATEADD(minute,-1,DATEADD(day,1,@last)),@atBoundary datetime2(0)=DATEADD(day,1,@last),
        @after datetime2(0)=DATEADD(day,2,@last);
BEGIN TRY
    DECLARE @other uniqueidentifier=NEWID();
    EXEC dbo.TaoPhieuThue '000000000003',N'Khách chồng lịch',NULL,NULL,NULL,@gap,@after,0,@other,@m,1;
    THROW 52008,N'Chấp nhận đặt trùng khoảng giặt.',1;
END TRY
BEGIN CATCH
    IF XACT_STATE()<>0 ROLLBACK;
    IF ERROR_NUMBER()<>51006 THROW;
END CATCH;
SET @other=NEWID();
EXEC dbo.TaoPhieuThue '000000000003',N'Khách sau khoảng giặt',NULL,NULL,NULL,@atBoundary,@after,0,@other,@m,1;
BEGIN TRY
    EXEC dbo.GiaoAoDaDat @id,@version;
    THROW 52009,N'Cho phép giao trước ngày đã đặt.',1;
END TRY
BEGIN CATCH
    IF XACT_STATE()<>0 ROLLBACK;
    IF ERROR_NUMBER()<>51116 THROW;
END CATCH;
EXEC dbo.DongPhieuThue @id,1,NULL,0;
IF NOT EXISTS(SELECT 1 FROM dbo.GiaoDichTien WHERE PhieuThueID=@id AND Loai='HOAN' AND SoTien=45000)
   OR NOT EXISTS(SELECT 1 FROM dbo.AoDai_Size WHERE AoDaiID=@ao AND SizeCode='M' AND DangThue=0)
   THROW 52010,N'Hủy đặt trước hoàn tiền hoặc cập nhật tồn sai.',1;
SET @other=NEWID();
EXEC dbo.TaoPhieuThue '000000000004',N'Khách nhận tiền hoàn',NULL,NULL,NULL,@now,@end,150000,@other,@m;
SELECT @id=PhieuThueID,@version=PhienBanGiaoDich FROM dbo.PhieuThue WHERE RequestId=@other;
SELECT @line=ChiTietID FROM dbo.ChiTietPhieuThue WHERE PhieuThueID=@id;
SET @details=(SELECT @line AS ChiTietID,1 AS TraBinhThuong,0 AS Mat,0 AS Hong,0 AS PhiHongMat,N'' AS GhiChu FOR JSON PATH);
EXEC dbo.NhanTraAo @id,@version,@now,0,-50000,@details;
IF NOT EXISTS(SELECT 1 FROM dbo.GiaoDichTien WHERE PhieuThueID=@id AND Loai='HOAN' AND SoTien=50000)
    THROW 52011,N'Sai số tiền hoàn khi quyết toán.',1;
DECLARE @size int=(SELECT SizeID FROM dbo.AoDai_Size WHERE AoDaiID=@ao AND SizeCode='M');
EXEC dbo.XongGiat @size,1;
IF NOT EXISTS(SELECT 1 FROM dbo.AoDai_Size WHERE SizeID=@size AND KhaDung=1 AND DuKienGiatXong IS NULL)
   THROW 52012,N'Áo giặt xong chưa trở lại kho.',1;
PRINT N'PASS: tính kỳ, lưu lại, trả từng phần, phiên bản cũ, mất/hỏng, thu thêm, hoàn, lịch và giặt.';
