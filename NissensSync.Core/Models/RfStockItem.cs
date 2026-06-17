namespace NissensSync.Core.Models;

public class RfStockItem
{
    public int Codigo { get; set; }
    public string Referencia { get; set; } = string.Empty;
    public string Referencia2 { get; set; } = string.Empty;
    public string Referencia3 { get; set; } = string.Empty;
    public int Idcliente { get; set; } = 582;
    public string Marca { get; set; } = "NISSENS";
    public int IdMarca { get; set; } = 145;
    public string Descripcion { get; set; } = string.Empty;
    public int Cantidad { get; set; }
    public int Precio { get; set; }
    public string Familia { get; set; } = string.Empty;
    public decimal ImporteCasco { get; set; } = 0;
    public string Fechabase { get; set; } = string.Empty;
    public decimal Precioom { get; set; } = 0;
    public string Fechaultimaentrada { get; set; } = string.Empty;
    public string Fechaultimasalida { get; set; } = string.Empty;
    public string Fechaultimomovimiento { get; set; } = string.Empty;
    public string UbicacionEstanteria { get; set; } = string.Empty;
    //public decimal Preciopvp { get; set; } = 0;
    public decimal Preciopue { get; set; } = 0;
    public string Almacen { get; set; } = string.Empty;
    public decimal Peso { get; set; } = 0;
    public decimal Largo { get; set; } = 0;
    public decimal Ancho { get; set; } = 0;
    public decimal Alto { get; set; } = 0;
}

public class RfApiResponse
{
    public bool Success { get; set; }
    public string? Message { get; set; }
    public int ItemsProcessed { get; set; }
    public List<string> Errors { get; set; } = [];
}