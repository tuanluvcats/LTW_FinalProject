using WebMVC_BanGaRan.Models;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.IO;
using System.Linq;
using System.Web;
using System.Web.Mvc;

public class AdminController : Controller
{
    QL_BanGaRanEntities1 db = new QL_BanGaRanEntities1();

    private void CheckAdmin()
    {
        if (HttpContext.Session["Role"]?.ToString() != "Admin")
        {
            HttpContext.Response.Redirect(Url.Action("Login", "Account"), false);
            HttpContext.ApplicationInstance.CompleteRequest();
        }
    }

    private string GetImagesRoot()
    {
        return Server.MapPath("~/Content/HinhAnhSP/");
    }

    private string GetTempImagesRoot()
    {
        return Server.MapPath("~/Content/HinhAnhSP_Temp/");
    }

    private void EnsureDir(string path)
    {
        if (!Directory.Exists(path))
        {
            Directory.CreateDirectory(path);
        }
    }

    private string CloneImageToTemp(string originalFileName)
    {
        if (string.IsNullOrWhiteSpace(originalFileName))
            return null;

        var originalsRoot = GetImagesRoot();
        var tempRoot = GetTempImagesRoot();
        EnsureDir(originalsRoot);
        EnsureDir(tempRoot);

        var sourcePath = Path.Combine(originalsRoot, originalFileName);
        if (!System.IO.File.Exists(sourcePath))
            return null;

        var extension = Path.GetExtension(originalFileName);
        var tempFileName = $"temp_{DateTime.Now:yyyyMMddHHmmss}_{Guid.NewGuid():N}{extension}";
        var tempPath = Path.Combine(tempRoot, tempFileName);

        System.IO.File.Copy(sourcePath, tempPath, overwrite: false);
        return tempFileName;
    }

    private bool TryDeleteTempImage(string tempFileName)
    {
        if (string.IsNullOrWhiteSpace(tempFileName))
            return false;

        var tempRoot = GetTempImagesRoot();
        var tempPath = Path.Combine(tempRoot, tempFileName);

        if (!tempPath.StartsWith(tempRoot, StringComparison.OrdinalIgnoreCase))
            return false; // guard against path traversal

        if (System.IO.File.Exists(tempPath))
        {
            System.IO.File.Delete(tempPath);
            return true;
        }
        return false;
    }

    private string[] CheckUploadEnvironment(int? expectedUploadBytes = null)
    {
        var warnings = new List<string>();
        try
        {
            var root = GetImagesRoot();
            var tempRoot = GetTempImagesRoot();

            foreach (var r in new[] { root, tempRoot })
            {
                if (!Directory.Exists(r))
                {
                    try { Directory.CreateDirectory(r); }
                    catch (Exception ex)
                    {
                        warnings.Add($"Không thể tạo thư mục {r}: " + ex.Message);
                        return warnings.ToArray();
                    }
                }

                try
                {
                    var testFile = Path.Combine(r, ".__write_test_" + Guid.NewGuid().ToString("N") + ".tmp");
                    System.IO.File.WriteAllText(testFile, "ok");
                    System.IO.File.Delete(testFile);
                }
                catch (IOException ex)
                {
                    warnings.Add($"Không ghi được vào {r}. Chi tiết: " + ex.Message);
                }
            }
        }
        catch (Exception ex)
        {
            warnings.Add("Lỗi khi kiểm tra thư mục ảnh: " + ex.Message);
        }

        return warnings.ToArray();
    }

    public ActionResult Index()
    {
        CheckAdmin();
        ViewBag.TongSanPham = db.SanPhams.Count();
        ViewBag.TongLoai = db.LoaiSanPhams.Count();
        ViewBag.TongHoaDon = db.HoaDons.Count();
        ViewBag.TongKhachHang = db.KhachHangs.Count();
        ViewBag.TongDoanhThu = db.HoaDons
            .Where(h => h.TrangThai == "Hoàn tất")
            .Sum(h => (decimal?)(h.TongTien ?? 0)) ?? 0;
        return View();
    }

    public ActionResult SanPham()
    {
        CheckAdmin();
        return View();
    }

    [HttpPost]
    public JsonResult UploadImage()
    {
        CheckAdmin();

        try
        {
            var file = Request.Files.Count > 0 ? Request.Files[0] : null;

            if (file == null || file.ContentLength == 0)
            {
                return Json(new { success = false, message = "Chưa chọn file ảnh" });
            }

            var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".gif" };
            var extension = Path.GetExtension(file.FileName).ToLower();

            if (!allowedExtensions.Contains(extension))
            {
                return Json(new { success = false, message = "Chỉ chấp nhận file ảnh: jpg, jpeg, png, gif" });
            }

            if (file.ContentLength > 5 * 1024 * 1024)
            {
                return Json(new { success = false, message = "File ảnh không được vượt quá 5MB" });
            }

            string fileName = $"{DateTime.Now:yyyyMMddHHmmss}_{Guid.NewGuid():N}{extension}";
            string originalsRoot = GetImagesRoot();
            EnsureDir(originalsRoot);

            file.SaveAs(Path.Combine(originalsRoot, fileName));

            return Json(new { success = true, fileName = fileName, message = "Upload thành công" });
        }
        catch (Exception ex)
        {
            return Json(new { success = false, message = "Lỗi upload: " + ex.Message });
        }
    }

    // GET: /Admin/PreviewImage?file=filename.jpg => returns a temp clone name
    [HttpGet]
    public JsonResult PreviewImage(string file)
    {
        CheckAdmin();
        var tempName = CloneImageToTemp(file);
        return Json(new { tempFile = tempName }, JsonRequestBehavior.AllowGet);
    }

    // POST: /Admin/DeletePreview
    [HttpPost]
    public JsonResult DeletePreview(string tempFile)
    {
        CheckAdmin();
        var ok = TryDeleteTempImage(tempFile);
        return Json(new { success = ok });
    }

    public ActionResult DonHang(string mode = "thang")
    {
        CheckAdmin();
        var list = db.HoaDons
              .Include(h => h.KhachHang)
              .OrderByDescending(h => h.NgayLap)
              .ToList();

        object data = null;
        if (mode == "ngay")
        {
            data = db.HoaDons
                     .Where(h => h.TrangThai == "Hoàn tất")
                     .GroupBy(h => h.NgayLap)
                     .Select(g => new
                     {
                         Ngay = g.Key,
                         TongTien = g.Sum(x => (decimal?)(x.TongTien ?? 0)) ?? 0
                     })
                     .OrderBy(x => x.Ngay)
                     .ToList();
        }
        else if (mode == "nam")
        {
            data = db.HoaDons
                     .Where(h => h.TrangThai == "Hoàn tất")
                     .GroupBy(h => h.NgayLap.Value.Year)
                     .Select(g => new
                     {
                         Nam = g.Key,
                         TongTien = g.Sum(x => (decimal?)(x.TongTien ?? 0)) ?? 0
                     })
                     .OrderBy(x => x.Nam)
                     .ToList();
        }
        else
        {
            data = db.HoaDons
                     .Where(h => h.TrangThai == "Hoàn tất")
                     .GroupBy(h => new { h.NgayLap.Value.Year, h.NgayLap.Value.Month })
                     .Select(g => new
                     {
                         Nam = g.Key.Year,
                         Thang = g.Key.Month,
                         TongTien = g.Sum(x => (decimal?)(x.TongTien ?? 0)) ?? 0
                     })
                     .OrderBy(x => x.Nam).ThenBy(x => x.Thang)
                     .ToList();
        }

        ViewBag.Mode = mode;
        ViewBag.ThongKe = data;
        return View(list);
    }

    [HttpGet]
    public ActionResult CapNhatDonHang(int? id)
    {
        CheckAdmin();
        var hd = db.HoaDons.Find(id);
        if (hd == null) return HttpNotFound();

        ViewBag.TrangThaiList = new SelectList(new[]
        {
            new { Value = "Chờ xác nhận", Text = "Chờ xác nhận" },
            new { Value = "Đang giao", Text = "Đang giao" },
            new { Value = "Hoàn tất", Text = "Hoàn tất" },
            new { Value = "Đã hủy", Text = "Đã hủy" }
        }, "Value", "Text", hd.TrangThai);

        var chiTiet = db.ChiTietHoaDons
                        .Where(ct => ct.MaHD == id)
                        .Include("SanPham")
                        .ToList();

        ViewBag.ChiTiet = chiTiet;
        return View(hd);
    }

    [HttpPost]
    public ActionResult CapNhatDonHang(HoaDon hd)
    {
        var existing = db.HoaDons.Find(hd.MaHD);
        if (existing == null) return HttpNotFound();

        existing.TrangThai = hd.TrangThai;
        var chiTiet = db.ChiTietHoaDons.Where(ct => ct.MaHD == hd.MaHD).ToList();
        existing.TongTien = chiTiet.Sum(x => (x.DonGia ?? 0) * (x.SoLuong ?? 0));

        db.SaveChanges();
        TempData["Success"] = "Cập nhật trạng thái & giá tiền hóa đơn thành công!";
        return RedirectToAction("DonHang");
    }
}