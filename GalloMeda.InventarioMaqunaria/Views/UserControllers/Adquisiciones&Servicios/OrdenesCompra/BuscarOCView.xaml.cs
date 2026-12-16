using GalloMeda.InventarioMaqunaria;
using Inventario.Desktop.ViewModels.AdqServ.OrdenesCompra;
using Microsoft.Extensions.DependencyInjection;
using System.Windows;
using System.Windows.Controls;

namespace Inventario.Desktop.Views.UserControllers.Adquisiciones_Servicios.OrdenesCompra
{
    /// <summary>
    /// Lógica de interacción para BuscarOCView.xaml
    /// </summary>
    public partial class BuscarOCView : UserControl
    {
        private readonly IServiceScope? _scope;

        public BuscarOCView()
        {
            InitializeComponent();

            _scope = App.ServiceProvider.CreateScope();
            var viewModel = _scope.ServiceProvider.GetRequiredService<BuscarOCViewModel>();

            // Configuramos la acción de recarga de la vista (firma Action<string>)
            viewModel.RecargarOCAction = _ =>
            {
                if (Parent is ContentControl parentControl)
                {
                    parentControl.Content = new BuscarOCView();
                }
            };

            DataContext = viewModel;
            Unloaded += OnUnloaded;
        }

        private void OnUnloaded(object sender, RoutedEventArgs e)
        {
            Unloaded -= OnUnloaded;
            _scope?.Dispose();
        }
    }
}