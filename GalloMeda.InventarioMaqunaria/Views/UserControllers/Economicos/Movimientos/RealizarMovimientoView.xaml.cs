using GalloMeda.InventarioMaqunaria;
using Inventario.Core.DTOs;
using Inventario.Core.Services.Economicos;
using Inventario.Core.Services.Logs;
using Inventario.Core.Services.UbicacionProyecto;
using Inventario.Desktop.ViewModels.EconomicosViewModel.Movimientos;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using System.Windows.Controls;
using Microsoft.Extensions.Configuration;

namespace Inventario.Desktop.Views.UserControllers.Economicos
{
    public partial class RealizarMovimientoView : UserControl
    {
        public RealizarMovimientoView()
        {
            InitializeComponent();
            var configuration = new ConfigurationBuilder()
              .SetBasePath(AppDomain.CurrentDomain.BaseDirectory)
              .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
              .Build();

            var ftpSettings = Options.Create(configuration.GetSection("ConfiguracionFtp").Get<FtpSettings>() ?? new FtpSettings());
                var context = new Data.Models.InventarioContext();
                var logsService = new LogsService(context);
                var ubicacionService = new UbicacionProyeectoService(context);
                var economicosService = new CatalogoEconomicosService(context, logsService);
                var movimientosService = new RealizarMovimientosService(context, logsService, ftpSettings);
                var gestorArchivosService = new GestorArchivosService(context, ftpSettings);
                var viewModel = new RealizarMovimientoViewModel(ubicacionService, economicosService, movimientosService, gestorArchivosService);

                viewModel.OnRegistroMovimientoCompletado = () =>
                {
                    if (this.Parent is ContentControl parentControl)
                    {
                        parentControl.Content = new HistorialMovimientosView();
                    }
                };

                this.DataContext = viewModel;
            }
        
    }
}