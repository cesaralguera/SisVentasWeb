using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Data;
using Microsoft.Data.SqlClient;
using SisVentasWeb.CapaDatos;
using SisVentasWeb.CapaNegocio;

namespace SisVentasWeb.Pages.Articulos
{
    [Authorize]
    public class IndexModel : PageModel
    {
        public DataTable ArticulosConStock { get; set; } = new();
        public DataTable Categorias        { get; set; } = new();
        public DataTable Presentaciones    { get; set; } = new();
        public int       TotalArticulos    { get; set; }
        public int       ConStock          { get; set; }
        public int       StockBajo         { get; set; }
        public int       SinStock          { get; set; }

        public void OnGet()
        {
            Categorias     = NCategoria.Mostrar();
            Presentaciones = new DPresentacion().Mostrar();

            // Cruzar articulos + stock en una sola consulta
            ArticulosConStock = GetArticulosConStock();

            TotalArticulos = ArticulosConStock.Rows.Count;
            foreach (DataRow row in ArticulosConStock.Rows)
            {
                var stock = row["Cantidad_Stock"] != DBNull.Value ? Convert.ToInt32(row["Cantidad_Stock"]) : 0;
                if (stock == 0) SinStock++;
                else if (stock < 5) StockBajo++;
                else ConStock++;
            }
        }

        private static DataTable GetArticulosConStock()
        {
            var dt = new DataTable();
            using var con = Conexion.GetConnection();
            // JOIN entre articulo, categoria, presentacion y detalle_ingreso para obtener stock
            var sql = @"
                SELECT
                    a.idarticulo,
                    a.codigo,
                    a.nombre,
                    a.descripcion,
                    a.idcategoria,
                    a.idpresentacion,
                    a.codbarra,
                    c.nombre        AS Categoria,
                    p.nombre        AS PRESENTACION,
                    ISNULL(SUM(di.stock_inicial), 0) AS Cantidad_Ingreso,
                    ISNULL(SUM(di.stock_actual),  0) AS Cantidad_Stock,
                    ISNULL(SUM(di.stock_inicial) - SUM(di.stock_actual), 0) AS Cantidad_Venta
                FROM articulo a
                INNER JOIN categoria    c  ON a.idcategoria    = c.idcategoria
                INNER JOIN presentacion p  ON a.idpresentacion = p.idpresentacion
                LEFT  JOIN detalle_ingreso di ON a.idarticulo  = di.idarticulo
                GROUP BY a.idarticulo, a.codigo, a.nombre, a.descripcion,
                         a.idcategoria, a.idpresentacion, a.codbarra,
                         c.nombre, p.nombre
                ORDER BY a.nombre";
            using var cmd = new SqlCommand(sql, con);
            new SqlDataAdapter(cmd).Fill(dt);
            return dt;
        }

        public IActionResult OnPostGuardar(int Idarticulo, string Codigo, string Nombre,
            string Descripcion, int Idcategoria, int Idpresentacion, string Codbarra)
        {
            var art = new DArticulo
            {
                Idarticulo     = Idarticulo,
                Codigo         = Codigo,
                Nombre         = Nombre.Trim().ToUpper(),
                Descripcion    = Descripcion,
                Idcategoria    = Idcategoria,
                Idpresentacion = Idpresentacion,
                Codbarra       = Codbarra
            };
            var rpta = Idarticulo == 0 ? NArticulo.Insertar(art) : NArticulo.Editar(art);
            TempData["Mensaje"] = rpta == "OK"
                ? (Idarticulo == 0 ? "Artículo creado correctamente." : "Artículo actualizado correctamente.")
                : rpta;
            TempData["EsError"] = rpta != "OK";
            return RedirectToPage();
        }

        public IActionResult OnPostEliminar(int id)
        {
            var rpta = NArticulo.Eliminar(id);
            TempData["Mensaje"] = rpta == "OK" ? "Artículo eliminado." : rpta;
            TempData["EsError"] = rpta != "OK";
            return RedirectToPage();
        }
    }
}
