using System;
using System.Linq;
using System.Windows.Forms;
using OriERP.DataAccess;
using OriERP.Models;
using OriERP.Services;

namespace OriERP.Forms
{
    internal sealed partial class FrmNhapAoDai : Form
    {
        private readonly Garment garment;
        private readonly decimal DonViGia;
        private readonly CatalogRepository catalog;
        private readonly FileStorageService files;
        private string imageSource;

        public FrmNhapAoDai(CatalogRepository catalog, FileStorageService files, Garment garment)
        {
            this.catalog = catalog;
            this.files = files;
            this.garment = garment;
            DonViGia = garment.GiaThue % 1000 == 0 ? 1000m : 1m;
            KhoiTaoGiaoDien();
            Disposed += (s, e) => Ui.ThayAnh(photo, null);
            received.Value = garment.NgayNhap;
            price.Value = garment.GiaThue / DonViGia;
            for (int i = 0; i < stock.Length; i++)
            {
                var size = garment.Stock.FirstOrDefault(row => row.SizeCode == Shop.Sizes[i]);
                if (size != null) stock[i].Value = size.SoLuong;
            }
            if (!String.IsNullOrEmpty(garment.HinhAnhPath))
                Ui.ThucHienAnToan(() => Ui.ThayAnh(photo, FileStorageService.TaoAnhXemTruoc(files.LayDuongDanAnh(garment.HinhAnhPath), photo.Width, photo.Height)));
        }

        private void ChonAnhAo()
        {
            var selected = Ui.ChonTepAnh(this);
            if (selected == null) return;
            var preview = FileStorageService.TaoAnhXemTruoc(selected, photo.Width, photo.Height);
            if (preview == null) throw new InvalidOperationException("Không tìm thấy ảnh.");
            Ui.ThayAnh(photo, preview);
            imageSource = selected;
        }

        private void LuuMauAo()
        {
            var gia = Ui.DocSoDangNhap(price);
            if (!gia.HasValue || gia.Value <= 0)
            {
                price.Focus();
                throw new InvalidOperationException("Nhập giá thuê lớn hơn 0 trước khi lưu mẫu áo.");
            }
            garment.GiaThue = gia.Value * DonViGia;
            garment.NgayNhap = received.Value.Date;
            garment.Stock.Clear();
            for (int i = 0; i < stock.Length; i++)
                garment.Stock.Add(new SizeStock { SizeCode = Shop.Sizes[i], SoLuong = (int)stock[i].Value });
            var code = catalog.LuuMauAo(garment, imageSource);
            Ui.ThongBao("Đã lưu mẫu " + code + ".");
            DialogResult = DialogResult.OK;
        }
    }
}
