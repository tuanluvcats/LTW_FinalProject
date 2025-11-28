using WebMVC_BanGaRan.Models;
using System.Linq;
using System.Web.Http;

namespace WebMVC_BanGaRan.ApiControllers
{
    public class ProductDTO
    {
        public int MaSP { get; set; }
        public string TenSP { get; set; }
        public decimal? Gia { get; set; }
        public string MoTa { get; set; }
        public int? SoLuong { get; set; }
        public string Anh { get; set; }
        public int? MaLoai { get; set; }
        public string TenLoai { get; set; }
    }

    [RoutePrefix("api/Product")]
    public class ProductController : ApiController
    {
        private readonly QL_BanGaRanEntities1 db = new QL_BanGaRanEntities1();

        // GET /api/Product
        [HttpGet]
        [Route("")]
        public IHttpActionResult GetAll()
        {
            var products = db.SanPhams
                .Select(sp => new ProductDTO
                {
                    MaSP = sp.MaSP,
                    TenSP = sp.TenSP,
                    Gia = sp.Gia,
                    MoTa = sp.MoTa,
                    SoLuong = sp.SoLuong,
                    Anh = sp.Anh,
                    MaLoai = sp.MaLoai,
                    TenLoai = sp.LoaiSanPham != null ? sp.LoaiSanPham.TenLoai : null
                })
                .ToList();
            return Ok(products);
        }

        // GET /api/Product/{id}
        [HttpGet]
        [Route("{id:int}")]
        public IHttpActionResult Get(int id)
        {
            var sp = db.SanPhams.Find(id);
            if (sp == null) return NotFound();

            var dto = new ProductDTO
            {
                MaSP = sp.MaSP,
                TenSP = sp.TenSP,
                Gia = sp.Gia,
                MoTa = sp.MoTa,
                SoLuong = sp.SoLuong,
                Anh = sp.Anh,
                MaLoai = sp.MaLoai,
                TenLoai = sp.LoaiSanPham?.TenLoai
            };
            return Ok(dto);
        }

        // GET /api/Product/Categories
        [HttpGet]
        [Route("Categories")]
        public IHttpActionResult GetCategories()
        {
            var list = db.LoaiSanPhams
                .Select(l => new { l.MaLoai, l.TenLoai })
                .ToList();
            return Ok(list);
        }

        // POST JSON create
        [HttpPost]
        [Route("")]
        public IHttpActionResult Create([FromBody] ProductDTO dto)
        {
            if (dto == null) return BadRequest("Dữ liệu rỗng");
            if (string.IsNullOrWhiteSpace(dto.TenSP)) return BadRequest("Tên sản phẩm trống");

            var sp = new SanPham
            {
                TenSP = dto.TenSP,
                Gia = dto.Gia ?? 0,
                MoTa = dto.MoTa,
                SoLuong = dto.SoLuong ?? 0,
                Anh = string.IsNullOrEmpty(dto.Anh) ? "default.jpg" : dto.Anh,
                MaLoai = dto.MaLoai
            };
            db.SanPhams.Add(sp);
            db.SaveChanges();
            return Ok(new { success = true, message = "Thêm sản phẩm thành công!", maSP = sp.MaSP });
        }

        // PUT JSON update
        [HttpPut]
        [Route("{id:int}")]
        public IHttpActionResult Update(int id, [FromBody] ProductDTO dto)
        {
            var sp = db.SanPhams.Find(id);
            if (sp == null) return NotFound();
            if (string.IsNullOrWhiteSpace(dto.TenSP))
                return BadRequest("Tên sản phẩm trống");

            sp.TenSP = dto.TenSP;
            sp.Gia = dto.Gia;
            sp.MoTa = dto.MoTa;
            sp.SoLuong = dto.SoLuong;
            sp.MaLoai = dto.MaLoai;
            if (!string.IsNullOrEmpty(dto.Anh))
                sp.Anh = dto.Anh;

            db.SaveChanges();
            return Ok(new { success = true, message = "Cập nhật thành công!" });
        }

        // DELETE
        [HttpDelete]
        [Route("{id:int}")]
        public IHttpActionResult Delete(int id)
        {
            var sp = db.SanPhams.Find(id);
            if (sp == null) return NotFound();

            db.SanPhams.Remove(sp);
            db.SaveChanges();
            return Ok(new { success = true, message = "Xóa thành công!" });
        }
    }
}