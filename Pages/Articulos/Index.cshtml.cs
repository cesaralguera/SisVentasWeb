using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Data;
using Microsoft.Data.SqlClient;
using SisVentasWeb.CapaDatos;
using SisVentasWeb.CapaNegocio;

namespace SisVentasWeb.Pages.Articulos
{
    [Authorize(Roles = "Administrador")]
    public class IndexModel : PageModel
    {
        public DataTable ArticulosConStock { get; set; } = new();
        public DataTable Categorias        { get; set; } = new();
        public DataTable Presentaciones    { get; set; } = new();
        public int       TotalArticulos    { get; set; }
        public int       ConStock          { get; set; }
        public int       StockBajo         { get; set; }
        public int       SinStock          { get; set; }
        public string?   FiltroNombre      { get; set; }  // label del filtro activo

        public void OnGet(int? cat = null, int? pres = null)
        {
            Categorias     = NCategoria.Mostrar();
            Presentaciones = NPresentacion.Mostrar();

            if (cat.HasValue)
            {
                var catRow = Categorias.Select($"idcategoria = {cat}").FirstOrDefault();
                FiltroNombre = catRow != null ? $"Categoría: {catRow["nombre"]}" : null;
            }
            else if (pres.HasValue)
            {
                var presRow = Presentaciones.Select($"idpresentacion = {pres}").FirstOrDefault();
                FiltroNombre = presRow != null ? $"Presentación: {presRow["nombre"]}" : null;
            }

            ArticulosConStock = GetArticulosConStock(cat, pres);

            TotalArticulos = ArticulosConStock.Rows.Count;
            foreach (DataRow row in ArticulosConStock.Rows)
            {
                var stock  = row["Cantidad_Stock"] != DBNull.Value ? Convert.ToDecimal(row["Cantidad_Stock"]) : 0;
                var minimo = row["stock_minimo"]   != DBNull.Value ? Convert.ToInt32(row["stock_minimo"])   : 5;
                if (stock == 0)           SinStock++;
                else if (stock <= minimo) StockBajo++;
                else                      ConStock++;
            }
        }

        private static DataTable GetArticulosConStock(int? cat = null, int? pres = null)
        {
            var dt = new DataTable();
            using var con = Conexion.GetConnection();
            var where = new List<string>();
            if (cat.HasValue)  where.Add("a.idcategoria    = @cat");
            if (pres.HasValue) where.Add("a.idpresentacion = @pres");
            var whereClause = where.Count > 0 ? "AND " + string.Join(" AND ", where) : "";

            var sql = $@"
                SELECT
                    a.idarticulo,
                    a.codigo,
                    a.nombre,
                    a.descripcion,
                    a.idcategoria,
                    a.idpresentacion,
                    a.codbarra,
                    a.precio_compra,
                    a.precio_venta,
                    a.stock_minimo,
                    a.estado,
                    a.vendido_por_peso,
                    c.nombre        AS Categoria,
                    p.nombre        AS PRESENTACION,
                    ISNULL(SUM(di.stock_inicial), 0)                            AS Cantidad_Ingreso,
                    ISNULL(SUM(di.stock_actual),  0)                            AS Cantidad_Stock,
                    ISNULL(SUM(di.stock_inicial) - SUM(di.stock_actual), 0)     AS Cantidad_Venta
                FROM articulo a
                INNER JOIN categoria    c  ON a.idcategoria    = c.idcategoria
                INNER JOIN presentacion p  ON a.idpresentacion = p.idpresentacion
                LEFT  JOIN detalle_ingreso di ON a.idarticulo  = di.idarticulo
                WHERE 1=1 {whereClause}
                GROUP BY a.idarticulo, a.codigo, a.nombre, a.descripcion,
                         a.idcategoria, a.idpresentacion, a.codbarra,
                         a.precio_compra, a.precio_venta, a.stock_minimo, a.estado,
                         a.vendido_por_peso, c.nombre, p.nombre
                ORDER BY a.nombre";

            using var cmd = new SqlCommand(sql, con);
            if (cat.HasValue)  cmd.Parameters.AddWithValue("@cat",  cat.Value);
            if (pres.HasValue) cmd.Parameters.AddWithValue("@pres", pres.Value);
            new SqlDataAdapter(cmd).Fill(dt);
            return dt;
        }

        public IActionResult OnPostGuardar(int Idarticulo, string Nombre,
            string Descripcion, int Idcategoria, int Idpresentacion, string Codbarra,
            decimal PrecioCompra = 0, decimal PrecioVenta = 0,
            int StockMinimo = 5, bool Estado = true, bool VendidoPorPeso = false)
        {
            var art = new DArticulo
            {
                Idarticulo     = Idarticulo,
                Nombre         = Nombre.Trim().ToUpper(),
                Descripcion    = Descripcion,
                Idcategoria    = Idcategoria,
                Idpresentacion = Idpresentacion,
                Codbarra       = Codbarra,
                PrecioCompra   = PrecioCompra < 0 ? 0 : PrecioCompra,
                PrecioVenta    = PrecioVenta  < 0 ? 0 : PrecioVenta,
                StockMinimo    = StockMinimo  < 0 ? 0 : StockMinimo,
                Estado         = Estado,
                VendidoPorPeso = VendidoPorPeso
            };
            var rpta = Idarticulo == 0 ? NArticulo.Insertar(art) : NArticulo.Editar(art);
            TempData["Mensaje"] = rpta == "OK"
                ? (Idarticulo == 0
                    ? $"Artículo creado. Código asignado: {art.Codigo}"
                    : "Artículo actualizado correctamente.")
                : rpta;
            TempData["EsError"] = rpta != "OK";
            return RedirectToPage();
        }

        public IActionResult OnPostEliminar(int id)
        {
            var rpta = NArticulo.Eliminar(id);
            TempData["Mensaje"] = rpta == "OK" ? "Artículo eliminado correctamente." : rpta;
            TempData["EsError"] = rpta != "OK";
            return RedirectToPage();
        }
    }
}
