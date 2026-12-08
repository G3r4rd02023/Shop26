namespace Shop.Modules.Orders.Domain.ValueObjects;

public sealed record DireccionEnvio
{
    private DireccionEnvio()
    {
    }

    private DireccionEnvio(
        string nombre,
        string linea1,
        string? linea2,
        string ciudad,
        string codigoPostal,
        string pais,
        string telefono,
        string? correo)
    {
        Nombre = nombre;
        Linea1 = linea1;
        Linea2 = linea2;
        Ciudad = ciudad;
        CodigoPostal = codigoPostal;
        Pais = pais;
        Telefono = telefono;
        Correo = correo;
    }

    public string Nombre { get; private set; } = string.Empty;
    public string Linea1 { get; private set; } = string.Empty;
    public string? Linea2 { get; private set; }
    public string Ciudad { get; private set; } = string.Empty;
    public string CodigoPostal { get; private set; } = string.Empty;
    public string Pais { get; private set; } = string.Empty;
    public string Telefono { get; private set; } = string.Empty;
    public string? Correo { get; private set; }

    public static DireccionEnvio Crear(
        string nombre,
        string linea1,
        string? linea2,
        string ciudad,
        string codigoPostal,
        string pais,
        string telefono,
        string? correo = null)
    {
        ValidarObligatorio(nombre, nameof(nombre), "El nombre");
        ValidarObligatorio(linea1, nameof(linea1), "La dirección");
        ValidarObligatorio(ciudad, nameof(ciudad), "La ciudad");
        ValidarObligatorio(codigoPostal, nameof(codigoPostal), "El código postal");
        ValidarObligatorio(pais, nameof(pais), "El país");
        ValidarObligatorio(telefono, nameof(telefono), "El teléfono");

        return new DireccionEnvio(
            nombre.Trim(),
            linea1.Trim(),
            string.IsNullOrWhiteSpace(linea2) ? null : linea2.Trim(),
            ciudad.Trim(),
            codigoPostal.Trim(),
            pais.Trim(),
            telefono.Trim(),
            string.IsNullOrWhiteSpace(correo) ? null : correo.Trim());
    }

    private static void ValidarObligatorio(string? valor, string parametro, string campo)
    {
        if (string.IsNullOrWhiteSpace(valor))
        {
            throw new ArgumentException($"{campo} es obligatorio.", parametro);
        }
    }
}
