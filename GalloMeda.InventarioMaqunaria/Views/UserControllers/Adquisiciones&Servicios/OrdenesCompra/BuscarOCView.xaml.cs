using GalloMeda.InventarioMaqunaria;
using Inventario.Desktop.ViewModels.AdqServ.OrdenesCompra;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Windows.Controls;

namespace Inventario.Desktop.Views.UserControllers.Adquisiciones_Servicios.OrdenesCompra
{
    /// <summary>
    /// Lógica de interacción para BuscarOCView.xaml
    /// </summary>
    public partial class BuscarOCView : UserControl
    {
        public BuscarOCView()
        {
            InitializeComponent();

            var scope = App.ServiceProvider.CreateScope();
            var viewModel = scope.ServiceProvider.GetRequiredService<BuscarOCViewModel>();

            this.DataContext = viewModel;
            this.Unloaded += (_, _) => scope.Dispose();
        }
    }
}