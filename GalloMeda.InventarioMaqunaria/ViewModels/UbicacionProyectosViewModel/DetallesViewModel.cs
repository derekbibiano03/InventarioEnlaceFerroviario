using Inventario.Core.Services.Economicos;
using Inventario.Core.Services.Logs;
using Inventario.Data.Models;
using Microsoft.Win32;
using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Input;

namespace Inventario.Desktop.ViewModels.UbicacionProyectosViewModel
{
    public class DetallesViewModel : INotifyPropertyChanged
    {

        private readonly InventarioContext _contextoBD;
        private readonly GestorArchivosService _archivosService;
        private CatalogoEconomico? _detalle;
        private ObservableCollection<CatalogoArchivo> _archivosAnexados;
        public CatalogoEconomico? Detalle
        {
            get => _detalle;
            set
            {
                _detalle = value;
                OnPropertyChanged();
            }
        }
        public ObservableCollection<CatalogoArchivo> ArchivosAnexados
        {
            get => _archivosAnexados;
            set
            {
                _archivosAnexados = value;
                OnPropertyChanged();
            }
        }

        public ICommand AbrirArchivoCommand { get; }
        public ICommand DescargarArchivoCommand { get; }

        public DetallesViewModel(string idEconomico, GestorArchivosService archivosService)
        {
            _contextoBD = new InventarioContext();
            _archivosService = archivosService;
            _archivosAnexados = new ObservableCollection<CatalogoArchivo>();
            AbrirArchivoCommand = new RelayCommand<CatalogoArchivo>(EjecutarAbrirArchivo);
            DescargarArchivoCommand = new RelayCommand<CatalogoArchivo>(EjecutarDescargarArchivo);
            CargarDatosCompletos(idEconomico);
        }

        private void CargarDatosCompletos(string idEconomico)
        {
            using (var context = new Data.Models.InventarioContext())
            {
                var contexto = new InventarioContext();
                var logsService = new LogsService(contexto);
                var servicio = new CatalogoEconomicosService(context, logsService);
                Detalle = servicio.ObtenerDetalleCompleto(idEconomico);

                if (Detalle?.EconomicosArchivos != null)
                {
                    var listaArchivos = Detalle.EconomicosArchivos
                        .Where(ae => ae.IdArchivoNavigation != null)
                        .Select(ae => ae.IdArchivoNavigation)
                        .ToList();

                    foreach (var archivo in listaArchivos)
                    {
                        if (archivo != null)
                        {
                            ArchivosAnexados.Add(archivo);
                        }
                    }
                }
            }
        }

        private void EjecutarAbrirArchivo(CatalogoArchivo archivo)
        {
            if (string.IsNullOrEmpty(archivo?.Archivo)) return;
            try
            {
                string rutaCompleta = _archivosService.ObtenerRutaAbsoluta(archivo.Archivo);

                if (!File.Exists(rutaCompleta))
                {
                    MessageBox.Show($"No se pudo recuperar el archivo físico desde el servidor de almacenamiento.",
                                    "Archivo No Encontrado", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                {
                    FileName = rutaCompleta,
                    UseShellExecute = true 
                });
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error al abrir el archivo: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void EjecutarDescargarArchivo(CatalogoArchivo archivo)
        {
            if (string.IsNullOrEmpty(archivo?.Archivo)) return;

            try
            {
                string rutaCompletaOrigen = _archivosService.ObtenerRutaAbsoluta(archivo.Archivo);

                if (!File.Exists(rutaCompletaOrigen))
                {
                    MessageBox.Show($"No se pudo recuperar el archivo de origen desde el servidor.",
                                    "Error de Origen", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                SaveFileDialog saveFileDialog = new SaveFileDialog
                {
                    FileName = archivo.NombreArchivo,
                    DefaultExt = Path.GetExtension(archivo.NombreArchivo),
                    Filter = $"Archivos ({Path.GetExtension(archivo.NombreArchivo)})|*{Path.GetExtension(archivo.NombreArchivo)}|Todos los archivos (*.*)|*.*"
                };

                if (saveFileDialog.ShowDialog() == true)
                {
                    File.Copy(rutaCompletaOrigen, saveFileDialog.FileName!, true);
                    MessageBox.Show("Archivo descargado y guardado exitosamente.", "Éxito", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error al guardar el archivo: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
        public event PropertyChangedEventHandler? PropertyChanged;

        protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}