using GalloMeda.InventarioMaqunaria;
using Inventario.Core.Services.Adq_Serv.AdquisicionService;
using Inventario.Core.Services.Adq_Serv.OrdenesCompra;
using Inventario.Core.Services.Catalogos;
using Inventario.Core.Services.Logs;
using Inventario.Core.Services.UbicacionProyecto;
using Inventario.Data.Models;
using Inventario.Desktop.ViewModels.AdqServ.OrdenesCompra;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Windows.Controls;

namespace Inventario.Desktop.Views.UserControllers.Adquisiciones_Servicios.OrdenesCompra
{
    public partial class OrdenCompraView : UserControl
    {
        public OrdenCompraView(string idRequisicion)
        {
            InitializeComponent();

            var scope = App.ServiceProvider.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<InventarioContext>();
            var adqService = scope.ServiceProvider.GetRequiredService<AdquisicionService>();
            var logs = scope.ServiceProvider.GetRequiredService<LogsService>();
            var ubicaciones = scope.ServiceProvider.GetRequiredService<UbicacionProyeectoService>();
            var ocService = scope.ServiceProvider.GetRequiredService<OrdenCompraService>();
            var divisaService = scope.ServiceProvider.GetRequiredService<CatalogoDivisasService>();
            var scopeFactory = scope.ServiceProvider.GetRequiredService<IServiceScopeFactory>();

            var viewModel = new OrdenCompraViewModel(context, idRequisicion, adqService, logs, ubicaciones, ocService, divisaService, scopeFactory);
            viewModel.CargarDatosRequisicion();
            this.DataContext = viewModel;

            this.Unloaded += (_, _) => scope.Dispose();
        }
    }
}