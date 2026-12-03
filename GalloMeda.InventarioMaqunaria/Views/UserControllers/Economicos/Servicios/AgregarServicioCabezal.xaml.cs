using Inventario.Core.DTOs;
using Inventario.Core.Services.Economicos;
using Inventario.Core.Services.Logs;
using Inventario.Core.Services.UbicacionProyecto;
using Inventario.Desktop.ViewModels.EconomicosViewModel.Servicios;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;

namespace Inventario.Desktop.Views.UserControllers.Economicos.Servicios
{
    public partial class AgregarServicioCabezal : UserControl
    {
        private readonly HashSet<string> _seleccionadas = new();

        public ObservableCollection<string> PartesSeleccionadas { get; } = new();

        public AgregarServicioCabezal()
        {
            InitializeComponent();
            ListaPartesSeleccionadas.ItemsSource = PartesSeleccionadas;

            var configuration = new ConfigurationBuilder()
               .SetBasePath(AppDomain.CurrentDomain.BaseDirectory)
               .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
               .Build();

            var ftpSettings = Options.Create(configuration.GetSection("ConfiguracionFtp").Get<FtpSettings>() ?? new FtpSettings());

            var context = new Data.Models.InventarioContext();
            var logsService = new LogsService(context);
            var economicosService = new CatalogoEconomicosService(context, logsService);
            var historialServiciosService = new HistorialServicioService(context, logsService, ftpSettings);
            var ubicacionesService = new UbicacionProyeectoService(context);

            var gestorArchivosService = new GestorArchivosService(context, ftpSettings);

            var viewModel = new AgregarServicioCabezalViewModel(
                economicosService,
                historialServiciosService,
                gestorArchivosService,
                ubicacionesService,
                onRegistroCompletado: () =>
                {
                    if (this.Parent is ContentControl parentControl)
                    {
                        parentControl.Content = new HistorialServicioView();
                    }
                });

            this.DataContext = viewModel;
        }

        private void Parte_Click(object sender, MouseButtonEventArgs e)
        {
            if (sender is not Shape shape || shape.Tag is not string idParte)
                return;

            if (!_seleccionadas.Add(idParte))
            {
                _seleccionadas.Remove(idParte);
            }

            bool estaActiva = _seleccionadas.Contains(idParte);
            AplicarEstiloSeleccion(idParte, estaActiva);
            RefrescarLista();
            e.Handled = true;
        }

        private void AplicarEstiloSeleccion(string tag, bool seleccionada)
        {
            foreach (var elemento in DiagramaCanvas.Children.OfType<Shape>())
            {
                if (string.Equals(elemento.Tag?.ToString(), tag, StringComparison.OrdinalIgnoreCase))
                {
                    elemento.Stroke = seleccionada ? Brushes.Red : ObtenerColorBordeOriginal(elemento);
                    elemento.StrokeThickness = seleccionada ? 4 : 2;
                }
            }
        }

        private static Brush ObtenerColorBordeOriginal(Shape shape)
        {
            // Amarillas tienen Fill #FFFF00; verdes #7ED957
            var fillColor = (shape.Fill as SolidColorBrush)?.Color;
            if (fillColor == Color.FromRgb(0xFF, 0xFF, 0x00))
                return new SolidColorBrush(Color.FromRgb(0xC4, 0x9A, 0x00));

            return new SolidColorBrush(Color.FromRgb(0x3B, 0x7A, 0x2A));
        }

        private void RefrescarLista()
        {
            PartesSeleccionadas.Clear();
            foreach (var parte in _seleccionadas)
            {
                PartesSeleccionadas.Add(parte);
            }

            if (DataContext is AgregarServicioCabezalViewModel vm)
            {
                vm.EstablecerPartesSeleccionadas(_seleccionadas);
            }
        }

        public void CargarPartesDesdeTexto(string? detalleCambio)
        {
            _seleccionadas.Clear();

            foreach (var elemento in DiagramaCanvas.Children.OfType<Shape>())
            {
                if (elemento.Tag is string tag && !string.IsNullOrWhiteSpace(tag))
                {
                    AplicarEstiloSeleccion(tag, false);
                }
            }

            foreach (var parte in AgregarServicioCabezalViewModel.ParsearPartes(detalleCambio))
            {
                _seleccionadas.Add(parte);
                AplicarEstiloSeleccion(parte, true);
            }

            RefrescarLista();
        }
    }
}