namespace AutenticacionSegura.Negocio
{
    // Resultado simple que devuelven los servicios a los controladores.
    public class ResultadoOperacion
    {
        public List<string> Errores { get; } = new();
        public bool Exito => Errores.Count == 0;
        public string Mensaje => string.Join(" ", Errores);

        public static ResultadoOperacion Ok() => new();

        public static ResultadoOperacion Fallo(params string[] errores)
        {
            var resultado = new ResultadoOperacion();
            resultado.Errores.AddRange(errores);
            if (resultado.Errores.Count == 0)
                resultado.Errores.Add("Ocurrió un error.");
            return resultado;
        }

        public static ResultadoOperacion Fallo(IEnumerable<string> errores) => Fallo(errores.ToArray());
    }
}
