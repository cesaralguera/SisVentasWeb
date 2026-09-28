using System.Data;
using SisVentasWeb.Pages.Consultas;

namespace SisVentasWeb.Pages.Consultas.Reportes
{
    public static class ReportesConsulta
    {
        public static ReporteData Construir(string tab, IndexModel m)
        {
            return tab switch
            {
                "stock"     => ConstruirStock(m),
                "stockcrit" => ConstruirStockCritico(m),
                "ventas"    => ConstruirVentas(m),
                "clientes"  => ConstruirPorCliente(m),
                "topart"    => ConstruirTopArticulos(m),
                "ingresos"  => ConstruirIngresos(m),
                "caja"      => ConstruirCaja(m),
                "precios"   => ConstruirPrecios(m),
                _           => throw new ArgumentException($"Pestaña de reporte no reconocida: {tab}")
            };
        }

        private static string Moneda(object valor) => "L " + string.Format("{0:N2}", valor);

        private static ReporteData ConstruirStock(IndexModel m)
        {
            var columnas = new[] { "Código", "Artículo", "Categoría", "Ingresado", "Stock actual", "Vendido", "% Vendido" };
            var filas = new List<string[]>();
            decimal sumIngresado = 0, sumStock = 0, sumVendido = 0;
            foreach (DataRow row in m.Stock.Rows)
            {
                var ingresado = Convert.ToDecimal(row["Cantidad_Ingreso"]);
                var stock     = Convert.ToDecimal(row["Cantidad_Stock"]);
                var vendido   = Convert.ToDecimal(row["Cantidad_Venta"]);
                var pct       = ingresado > 0 ? (double)(vendido * 100 / ingresado) : 0;
                sumIngresado += ingresado;
                sumStock     += stock;
                sumVendido   += vendido;
                filas.Add(new[]
                {
                    row["codigo"].ToString() ?? "",
                    row["nombre"].ToString() ?? "",
                    row["Categoria"].ToString() ?? "",
                    ingresado.ToString("0.###"),
                    stock.ToString("0.###"),
                    vendido.ToString("0.###"),
                    pct.ToString("0") + "%"
                });
            }
            var pie = new[] { "", "", "TOTAL:", sumIngresado.ToString("0.###"), sumStock.ToString("0.###"), sumVendido.ToString("0.###"), "" };
            return new ReporteData("Reporte de Stock General", columnas, filas, pie);
        }

        private static ReporteData ConstruirStockCritico(IndexModel m)
        {
            var columnas = new[] { "Código", "Artículo", "Categoría", "Presentación", "Stock actual", "Stock mínimo", "Precio", "Nivel" };
            var filas = new List<string[]>();
            foreach (DataRow row in m.StockCritico.Rows)
            {
                filas.Add(new[]
                {
                    row["codigo"].ToString() ?? "",
                    row["articulo"].ToString() ?? "",
                    row["categoria"].ToString() ?? "",
                    row["presentacion"].ToString() ?? "",
                    row["stock_actual"].ToString() ?? "",
                    row["stock_minimo"].ToString() ?? "",
                    Moneda(row["precio_venta"]),
                    row["nivel"].ToString() ?? ""
                });
            }
            if (filas.Count == 0)
                filas.Add(new[] { "Todos los artículos tienen stock suficiente.", "", "", "", "", "", "", "" });
            return new ReporteData("Reporte de Stock Crítico", columnas, filas, null);
        }

        private static ReporteData ConstruirVentas(IndexModel m)
        {
            var columnas = new[] { "#", "Factura", "Cliente", "Cajero", "Fecha", "Subtotal", "ISV", "Total" };
            var filas = new List<string[]>();
            foreach (DataRow row in m.Ventas.Rows)
            {
                filas.Add(new[]
                {
                    row["idventa"].ToString() ?? "",
                    row["numero_factura"].ToString() ?? "",
                    row["nombre_cliente"].ToString() ?? "",
                    row["nombre_cajero"].ToString() ?? "",
                    Convert.ToDateTime(row["fecha"]).ToString("dd/MM/yyyy HH:mm"),
                    Moneda(row["subtotal"]),
                    Moneda(row["monto_isv"]) + " (" + row["isv_porcentaje"] + "%)",
                    Moneda(row["total"])
                });
            }
            var pie = new[] { "", "", "", "", "TOTAL GENERAL:", "", "", Moneda(m.TotalVentas) };
            return new ReporteData("Reporte de Ventas", columnas, filas, pie);
        }

        private static ReporteData ConstruirPorCliente(IndexModel m)
        {
            var columnas = new[] { "#", "Código", "Cliente", "Teléfono", "N° Facturas", "Total comprado", "Última compra", "Part. %" };
            var filas = new List<string[]>();
            int rank = 0, sumFacturas = 0;
            foreach (DataRow row in m.PorCliente.Rows)
            {
                rank++;
                var totalRow = Convert.ToDecimal(row["total_comprado"]);
                var pctCli   = m.TotalVentas > 0 ? (totalRow * 100m / m.TotalVentas) : 0m;
                var numFacturas = Convert.ToInt32(row["num_facturas"]);
                sumFacturas += numFacturas;
                filas.Add(new[]
                {
                    rank.ToString(),
                    row["codigo"].ToString() ?? "",
                    row["cliente"].ToString() ?? "",
                    row["telefono"].ToString() ?? "",
                    numFacturas.ToString(),
                    Moneda(totalRow),
                    row["ultima_compra"] != DBNull.Value ? Convert.ToDateTime(row["ultima_compra"]).ToString("dd/MM/yyyy") : "-",
                    pctCli.ToString("0.0") + "%"
                });
            }
            var pie = new[] { "", "", "", "TOTAL:", sumFacturas.ToString(), Moneda(m.TotalVentas), "", "" };
            return new ReporteData("Ventas por Cliente", columnas, filas, pie);
        }

        private static ReporteData ConstruirTopArticulos(IndexModel m)
        {
            var columnas = new[] { "#", "Código", "Artículo", "Categoría", "Precio unit.", "Unidades", "N° Ventas", "Monto total", "Part. %" };
            var filas = new List<string[]>();
            int rank = 0;
            foreach (DataRow row in m.TopArticulos.Rows)
            {
                rank++;
                var monto  = Convert.ToDecimal(row["total_monto"]);
                var unid   = Convert.ToDecimal(row["total_unidades"]);
                var pctTop = m.TotalTopMonto > 0 ? (monto * 100m / m.TotalTopMonto) : 0m;
                var medal  = rank == 1 ? "🥇" : rank == 2 ? "🥈" : rank == 3 ? "🥉" : rank.ToString();
                filas.Add(new[]
                {
                    medal,
                    row["codigo"].ToString() ?? "",
                    row["articulo"].ToString() ?? "",
                    row["categoria"].ToString() ?? "",
                    Moneda(row["precio_venta"]),
                    unid.ToString("0.###"),
                    row["num_ventas"].ToString() ?? "",
                    Moneda(monto),
                    pctTop.ToString("0.0") + "%"
                });
            }
            var pie = new[] { "", "", "", "", "TOTAL:", m.TotalTopUnid.ToString("0.###"), "", Moneda(m.TotalTopMonto), "" };
            return new ReporteData("Top Artículos Más Vendidos", columnas, filas, pie);
        }

        private static ReporteData ConstruirIngresos(IndexModel m)
        {
            var columnas = new[] { "#", "Proveedor", "Trabajador", "Fecha", "Comprobante", "Total", "IGV", "Estado" };
            var filas = new List<string[]>();
            foreach (DataRow row in m.Ingresos.Rows)
            {
                filas.Add(new[]
                {
                    row["idingreso"].ToString() ?? "",
                    row["Proveedor"].ToString() ?? "",
                    row["Trabajador"].ToString() ?? "",
                    Convert.ToDateTime(row["fecha"]).ToString("dd/MM/yyyy"),
                    $"{row["tipo_comprobante"]} {row["serie"]}-{row["correlativo"]}",
                    Moneda(row["Total"]),
                    row["Impuesto"] + "%",
                    row["estado"].ToString() ?? ""
                });
            }
            var pie = new[] { "", "", "", "", "TOTAL GENERAL:", "", "", Moneda(m.TotalIngresos) };
            return new ReporteData("Reporte de Ingresos", columnas, filas, pie);
        }

        private static ReporteData ConstruirCaja(IndexModel m)
        {
            var columnas = new[]
            {
                "#", "Caja", "Cajero", "Apertura", "Cierre",
                "Fondo ini.", "Ventas", "Egresos",
                "Saldo esp.", "Contado", "Diferencia", "Estado"
            };
            var filas = new List<string[]>();
            foreach (DataRow row in m.CajaHistorial.Rows)
            {
                var dif      = row["diferencia"] != DBNull.Value ? Convert.ToDecimal(row["diferencia"]) : 0m;
                var difLabel = dif < 0 ? "Faltante" : dif > 0 ? "Sobrante" : "Exacto";
                var cerrada  = row["estado"].ToString() == "CERRADA";
                filas.Add(new[]
                {
                    "#" + row["idcaja"],
                    row["nombre_caja"].ToString() ?? "",
                    row["cajero"].ToString() ?? "",
                    Convert.ToDateTime(row["fecha_apertura"]).ToString("dd/MM/yy HH:mm"),
                    row["fecha_cierre"] != DBNull.Value ? Convert.ToDateTime(row["fecha_cierre"]).ToString("dd/MM/yy HH:mm") : "—",
                    Moneda(row["monto_inicial"]),
                    Moneda(row["total_ventas"]),
                    Moneda(row["total_egresos"]),
                    row["saldo_esperado"] != DBNull.Value ? Moneda(row["saldo_esperado"]) : "—",
                    row["monto_contado"] != DBNull.Value ? Moneda(row["monto_contado"]) : "—",
                    cerrada ? $"{difLabel} L {Math.Abs(dif):N2}" : "—",
                    cerrada ? "Cerrada" : "Abierta"
                });
            }
            if (filas.Count == 0)
            {
                filas.Add(new[] { "Sin registros de caja para el período seleccionado.", "", "", "", "", "", "", "", "", "", "", "" });
                return new ReporteData("Historial de Caja", columnas, filas, null);
            }
            var pie = new[]
            {
                "", "", "", "", "", "TOTALES DEL PERÍODO:",
                Moneda(m.TotalCajaVentas), Moneda(m.TotalCajaEgresos), "", "",
                Moneda(Math.Abs(m.TotalCajaDiferencia)), ""
            };
            return new ReporteData("Historial de Caja", columnas, filas, pie);
        }

        private static ReporteData ConstruirPrecios(IndexModel m)
        {
            var columnas = m.EsAdmin
                ? new[] { "Código", "Artículo", "Categoría", "Presentación", "Precio de venta", "Stock disponible" }
                : new[] { "Código", "Artículo", "Categoría", "Presentación", "Precio de venta" };
            var filas = new List<string[]>();
            foreach (DataRow row in m.Precios.Rows)
            {
                var codigo = row["codigo"].ToString() ?? "";
                if (!string.IsNullOrEmpty(row["codbarra"]?.ToString()))
                    codigo += " / " + row["codbarra"];
                var nombre = row["nombre"].ToString() ?? "";
                if (!string.IsNullOrEmpty(row["descripcion"]?.ToString()))
                    nombre += " - " + row["descripcion"];

                var fila = new List<string>
                {
                    codigo,
                    nombre,
                    row["categoria"].ToString() ?? "",
                    row["presentacion"].ToString() ?? "",
                    Moneda(row["precio_venta"])
                };
                if (m.EsAdmin)
                    fila.Add(row["stock_disponible"].ToString() ?? "");
                filas.Add(fila.ToArray());
            }
            var pieTexto = $"{m.Precios.Rows.Count} artículo(s) en catálogo";
            var pie = m.EsAdmin
                ? new[] { pieTexto, "", "", "", "", "" }
                : new[] { pieTexto, "", "", "", "" };
            return new ReporteData("Lista de Precios", columnas, filas, pie);
        }
    }
}
