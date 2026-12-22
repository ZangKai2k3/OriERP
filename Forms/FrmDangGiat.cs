using System;
using System.Windows.Forms;
using OriERP.DataAccess;

namespace OriERP.Forms
{
    internal sealed partial class FrmDangGiat : Form
    {
        private readonly CatalogRepository catalog;

        public FrmDangGiat(CatalogRepository catalog)
        {
            this.catalog = catalog;
            KhoiTaoGiaoDien();
            CapNhatSoAoDangGiat();
            Shown += (s, e) => Ui.ThucHienAnToan(LamMoiDanhSachGiat);
        }

        private void LamMoiDanhSachGiat()
        {
            grid.DataSource = catalog.LayAoDangGiat();
            if (grid.CurrentCell == null && grid.Rows.Count > 0)
                grid.CurrentCell = grid.Rows[0].Cells["MaAo"];
            CapNhatSoAoDangGiat();
        }

        private void CapNhatSoAoDangGiat()
        {
            var row = Ui.LayDongDangChon(grid);
            done.Enabled = quantity.Enabled = row != null;
            var count = row == null ? 0 : (int)row["DangGiat"];
            quantity.Minimum = 0;
            quantity.Maximum = count;
            quantity.Minimum = count == 0 ? 0 : 1;
            quantity.Value = count;
        }

        private void XacNhanGiatXong()
        {
            var row = Ui.LayDongDangChon(grid);
            if (row == null || quantity.Value == 0) return;
            catalog.XacNhanGiatXong((int)row["SizeID"], (int)quantity.Value);
            LamMoiDanhSachGiat();
        }
    }
}
