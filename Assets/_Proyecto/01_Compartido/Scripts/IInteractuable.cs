namespace Proyecto.Compartido
{
    /// <summary>Algo que el jugador puede usar mirándolo y presionando E.</summary>
    public interface IInteractuable
    {
        string Indicacion { get; }
        void Interactuar();
    }
}
