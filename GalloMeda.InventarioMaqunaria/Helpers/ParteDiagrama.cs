using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text;

namespace Inventario.Desktop.Helpers
{
    public class ParteDiagrama : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;

        private bool _estaSeleccionada;

        public string Id { get; set; } = string.Empty;
        public string Tipo { get; set; } = string.Empty; // "Amarilla", "Verde" o "Fija"
        public string Etiqueta { get; set; } = string.Empty;

        public bool EstaSeleccionada
        {
            get => _estaSeleccionada;
            set
            {
                if (_estaSeleccionada != value)
                {
                    _estaSeleccionada = value;
                    PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(EstaSeleccionada)));
                }
            }
        }
    }
}
