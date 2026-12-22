using System;
using System.Data;
using System.Text;
using System.Windows.Forms;
using OriERP.DataAccess;
using OriERP.Models;
using OriERP.Services;

namespace OriERP.Forms
{
    internal sealed partial class FrmDanhMucAoDai : Form
    {
        private readonly CatalogRepository catalog;
        private readonly FileStorageService files;
        private DataTable source;
        private bool xemMauAn;

        public FrmDanhMucAoDai(CatalogRepository catalog, FileStorageService files)
        {
            this.catalog = catalog;
            this.files = files;
            KhoiTaoGiaoDien();
            Shown += (s, e) => Ui.ThucHienAnToan(LamMoiDanhMuc);
            CapNhatNutThaoTac();
        }

        private void LamMoiDanhMuc()
        {
            TaiDanhMuc(xemMauAn);
        }

        private void TaiDanhMuc(bool mauAn)
        {
            source = mauAn ? catalog.LayMauDaAn() : catalog.LayDanhMuc();
            xemMauAn = mauAn;
            title.Text = mauAn ? "Mẫu áo đã ẩn" : "Danh mục áo dài";
            toggle.Text = mauAn ? "Về danh mục áo dài" : "Xem mẫu đã ẩn";
            hide.Text = mauAn ? "Khôi phục mẫu" : "Ẩn mẫu";
            add.Enabled = !mauAn;
            grid.Columns["KhaDung"].Visible = !mauAn;
            LocDanhMuc();
            grid.DataSource = source.DefaultView;
            CapNhatNutThaoTac();
        }

        private void LocDanhMuc()
        {
            if (source == null) return;
            var term = new StringBuilder();
            foreach (char character in search.Text.Trim())
            {
                if (character == '\'') term.Append("''");
                else if (character == '[' || character == ']' || character == '%' || character == '*')
                    term.Append('[').Append(character).Append(']');
                else term.Append(character);
            }
            source.DefaultView.RowFilter = term.Length == 0 ? "" :
                String.Format("MaAo LIKE '%{0}%'", term);
            status.Text = source.DefaultView.Count == 0
                ? (xemMauAn ? "Không có mẫu đã ẩn phù hợp." : "Không có mẫu áo phù hợp.")
                : source.DefaultView.Count + " mẫu";
        }

        private void CapNhatNutThaoTac()
        {
            if (edit == null || hide == null) return;
            hide.Enabled = Ui.LayDongDangChon(grid) != null;
            edit.Enabled = !xemMauAn && hide.Enabled;
        }

        private void ThemMauAo()
        {
            using (var form = new FrmNhapAoDai(catalog, files, new Garment { MaAo = catalog.XemMaAoTiepTheo() }))
                if (form.ShowDialog(this) == DialogResult.OK) LamMoiDanhMuc();
        }

        private void SuaMauAo()
        {
            var selected = Ui.LayDongDangChon(grid);
            if (selected == null || xemMauAn) return;
            using (var form = new FrmNhapAoDai(catalog, files, catalog.DocMauAo(selected)))
                if (form.ShowDialog(this) == DialogResult.OK) LamMoiDanhMuc();
        }

        private void DoiTrangThaiMauDaChon()
        {
            var selected = Ui.LayDongDangChon(grid);
            if (selected == null) return;
            var id = (int)selected["AoDaiID"];
            string maAo = (string)selected["MaAo"];
            if (xemMauAn)
            {
                if (!Ui.HoiXacNhan("Đưa mẫu " + maAo + " trở lại danh mục?")) return;
                catalog.KhoiPhucMauAo(id);
            }
            else
            {
                if (!Ui.HoiXacNhan("Ẩn mẫu " + maAo + " khỏi danh mục?")) return;
                catalog.AnMauAo(id);
            }
            LamMoiDanhMuc();
        }
    }
}
