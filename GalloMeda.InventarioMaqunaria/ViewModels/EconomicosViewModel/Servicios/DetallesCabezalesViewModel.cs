using Inventario.Core.DTOs;
using Inventario.Core.Services.Economicos;
using Inventario.Core.Services.Logs;
using Inventario.Core.Services.UbicacionProyecto;
using Inventario.Data.Models;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Input;

namespace Inventario.Desktop.ViewModels.EconomicosViewModel.Servicios
{
    public class DetallesCabezalesViewModel : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;

        protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        private readonly GestorArchivosService _archivosService;
        private readonly UbicacionProyeectoService _ubicacionesService;
        private HistorialServicio? _detalle;
        private DateTime? _fechaMantenimientoDateTime;
        private ObservableCollection<CatalogoArchivo> _archivosAnexados;
        private ObservableCollection<CatalogoUbicacionesProyecto> _ubicaciones;

        public HistorialServicio? Detalle
        {
            get => _detalle;
            set
            {
                _detalle = value;
                FechaMantenimientoDateTime = value?.FechaMantenimiento.ToDateTime(TimeOnly.MinValue);
                OnPropertyChanged();
                DetalleCargado?.Invoke(this, _detalle?.DetalleCambio);
            }
        }

        public DateTime? FechaMantenimientoDateTime
        {
            get => _fechaMantenimientoDateTime;
            set
            {
                _fechaMantenimientoDateTime = value;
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

        public ObservableCollection<CatalogoUbicacionesProyecto> Ubicaciones
        {
            get => _ubicaciones;
            set
            {
                _ubicaciones = value;
                OnPropertyChanged();
            }
        }

        public event EventHandler<string?>? DetalleCargado;

        public ICommand AbrirArchivoCommand { get; }
        public ICommand DescargarArchivoCommand { get; }

        public DetallesCabezalesViewModel(
            int idServicio,
            GestorArchivosService archivosService,
            UbicacionProyeectoService ubicacionesService)
        {
            _archivosService = archivosService;
            _ubicacionesService = ubicacionesService;
            _archivosAnexados = new ObservableCollection<CatalogoArchivo>();
            _ubicaciones = new ObservableCollection<CatalogoUbicacionesProyecto>();

            AbrirArchivoCommand = new RelayCommand<CatalogoArchivo>(EjecutarAbrirArchivo);
            DescargarArchivoCommand = new RelayCommand<CatalogoArchivo>(EjecutarDescargarArchivo);

            CargarUbicaciones();
            CargarDatosCompletos(idServicio);
        }

        public static IReadOnlyList<string> ParsearPartes(string? detalleCambio)
        {
            if (string.IsNullOrWhiteSpace(detalleCambio))
                return Array.Empty<string>();

            return detalleCambio
                .Split('|', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        private void CargarUbicaciones()
        {
            var datosUbicacion = _ubicacionesService.ObtenerUbicaciones();
            Ubicaciones.Clear();
            foreach (var ubicacion in datosUbicacion)
            {
                Ubicaciones.Add(ubicacion);
            }
        }

        private void CargarDatosCompletos(int idServicio)
        {
            var configuration = new ConfigurationBuilder()
                .SetBasePath(AppDomain.CurrentDomain.BaseDirectory)
                .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
                .Build();

            var ftpSettings = Options.Create(
                configuration.GetSection("ConfiguracionFtp").Get<FtpSettings>() ?? new FtpSettings());

            using var context = new InventarioContext();
            var logsService = new LogsService(context);
            var servicio = new HistorialServicioService(context, logsService, ftpSettings);

            Detalle = servicio.ObtenerDetalleCabezal(idServicio);

            ArchivosAnexados.Clear();
            if (Detalle?.ServicioArchivos != null)
            {
                var listaArchivos = Detalle.ServicioArchivos
                    .Where(ae => ae.IdArchivoNavigation != null)
                    .Select(ae => ae.IdArchivoNavigation!)
                    .ToList();

                foreach (var archivo in listaArchivos)
                {
                    ArchivosAnexados.Add(archivo);
                }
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
                    MessageBox.Show("No se pudo recuperar el archivo de origen desde el servidor.",
                        "Error de Origen", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                string nombreBase = archivo.NombreArchivo ?? Path.GetFileName(archivo.Archivo);
                string extension = Path.GetExtension(nombreBase);

                SaveFileDialog saveFileDialog = new SaveFileDialog
                {
                    FileName = nombreBase,
                    DefaultExt = extension,
                    Filter = string.IsNullOrWhiteSpace(extension)
                        ? "Todos los archivos (*.*)|*.*"
                        : $"Archivos (*{extension})|*{extension}|Todos los archivos (*.*)|*.*"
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

        private void EjecutarAbrirArchivo(CatalogoArchivo archivo)
        {
            if (string.IsNullOrEmpty(archivo?.Archivo)) return;
            try
            {
                string rutaCompleta = _archivosService.ObtenerRutaAbsoluta(archivo.Archivo);

                if (!File.Exists(rutaCompleta))
                {
                    MessageBox.Show("No se pudo recuperar el archivo físico desde el servidor de almacenamiento.",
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
    }
}