using Inventario.Core.Services.Adq_Serv.Pagos;
using Microsoft.Win32;
using System;
using System.ComponentModel;
using System.IO;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Input;

namespace Inventario.Desktop.ViewModels.AdqServ.Pagos
{
    public class PagosViewModel : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;

        protected void OnPropertyChanged([CallerMemberName] string? name = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }

        private readonly PagosService _pagosService;

        public ICommand AgregarPagoCommand { get; }
        public ICommand SeleccionarArchivoCommand { get; }

        private decimal _monto;
        public decimal Monto
        {
            get => _monto;
            set
            {
                _monto = value;
                OnPropertyChanged();
            }
        }

        private string? _idOCTexto;
        public string? IdOCTexto
        {
            get => _idOCTexto;
            set
            {
                _idOCTexto = value;
                OnPropertyChanged();
            }
        }

        private string? _rutaArchivoLocal;
        public string? RutaArchivoLocal
        {
            get => _rutaArchivoLocal;
            set
            {
                _rutaArchivoLocal = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(NombreArchivoMostrar));
            }
        }

        // Propiedad útil para mostrar en el XAML solo el nombre del archivo seleccionado
        public string NombreArchivoMostrar =>
            string.IsNullOrWhiteSpace(RutaArchivoLocal)
                ? "Ningún archivo seleccionado"
                : Path.GetFileName(RutaArchivoLocal);

        // Inyecta PagosService directamente desde el contenedor de DI
        public PagosViewModel(PagosService pagosService)
        {
            _pagosService = pagosService ?? throw new ArgumentNullException(nameof(pagosService));
            AgregarPagoCommand = new RelayCommand(AgregarPago);
            SeleccionarArchivoCommand = new RelayCommand(SeleccionarArchivo);
        }

        private void SeleccionarArchivo()
        {
            var openFileDialog = new OpenFileDialog
            {
                Title = "Seleccionar comprobante de pago",
                Filter = "Documentos e imágenes (*.pdf;*.jpg;*.jpeg;*.png)|*.pdf;*.jpg;*.jpeg;*.png|Todos los archivos (*.*)|*.*"
            };

            if (openFileDialog.ShowDialog() == true)
            {
                RutaArchivoLocal = openFileDialog.FileName;
            }
        }

        public void AgregarPago()
        {
            if (string.IsNullOrWhiteSpace(IdOCTexto))
            {
                MessageBox.Show("Debes ingresar el ID de la Orden de Compra.", "Validación", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (string.IsNullOrWhiteSpace(RutaArchivoLocal))
            {
                MessageBox.Show("Debes seleccionar un archivo de comprobante.", "Validación", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                // Se genera un nombre único para evitar sobrescribir archivos en el FTP
                string extension = Path.GetExtension(RutaArchivoLocal);
                string nombreArchivoRemoto = $"OC_{IdOCTexto.Trim()}_{DateTime.Now:yyyyMMdd_HHmmss}{extension}";

                bool guardarPago = _pagosService.NuevoPagoOrdenCompra(
                    IdOCTexto.Trim(),
                    RutaArchivoLocal,
                    nombreArchivoRemoto,
                    Monto
                );

                if (guardarPago)
                {
                    MessageBox.Show("¡Pago registrado exitosamente!", "Éxito", MessageBoxButton.OK, MessageBoxImage.Information);
                    LimpiarFormulario();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Error al registrar pago", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LimpiarFormulario()
        {
            IdOCTexto = string.Empty;
            Monto = 0;
            RutaArchivoLocal = string.Empty;
        }
    }
}