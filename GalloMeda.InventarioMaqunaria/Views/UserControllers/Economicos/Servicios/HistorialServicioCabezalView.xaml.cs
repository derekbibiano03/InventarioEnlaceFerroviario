using Inventario.Core.DTOs;
using Inventario.Core.Services.Economicos;
using Inventario.Core.Services.Logs;
using Inventario.Core.Services.UbicacionProyecto;
using Inventario.Desktop.ViewModels.EconomicosViewModel.Servicios;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using System.Windows;
using System.Windows.Controls;

namespace Inventario.Desktop.Views.UserControllers.Economicos.Servicios
{
    public partial class HistorialServicioCabezalView : UserControl
    {
        public HistorialServicioCabezalView()
        {
            InitializeComponent();
            var configuration = new ConfigurationBuilder()
               .SetBasePath(AppDomain.CurrentDomain.BaseDirectory)
               .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
               .Build();

            var ftpSettings = Options.Create(configuration.GetSection("ConfiguracionFtp").Get<FtpSettings>() ?? new FtpSettings());

            var context = new Data.Models.InventarioContext();
            var logsService = new LogsService(context);
            var economicosService = new CatalogoEconomicosService(context, logsService);

            var gestorarchivo = new GestorArchivosService(context, ftpSettings);
            var historialServicio = new HistorialServicioService(context, logsService, ftpSettings);
            var ubicacionService = new UbicacionProyeectoService(context);
            var viewModel = new HistorialServicioCabezalViewModel(
                economicosService,
                historialServicio,
                gestorarchivo,
                ubicacionService,
                onRegistroCompletado: () =>
                {
                    if (this.Parent is ContentControl parentControl)
                    {
                        parentControl.Content = new HistorialServicioCabezalView();
                    }
                });

            viewModel.NavegarADetalleRequested += (_, idServicio) =>
            {
                var vistaDetalle = new DetalleswCabezalesView(idServicio);

                if (this.Parent is ContentControl parentControl)
                {
                    parentControl.Content = vistaDetalle;
                    return;
                }

                var ventana = new Window
                {
                    Title = $"Detalle de Servicio #{idServicio}",
                    Content = vistaDetalle,
                    Width = 980,
                    Height = 760,
                    WindowStartupLocation = WindowStartupLocation.CenterOwner,
                    Owner = Window.GetWindow(this)
                };
                ventana.ShowDialog();
            };

            this.DataContext = viewModel;
        }
    }
}