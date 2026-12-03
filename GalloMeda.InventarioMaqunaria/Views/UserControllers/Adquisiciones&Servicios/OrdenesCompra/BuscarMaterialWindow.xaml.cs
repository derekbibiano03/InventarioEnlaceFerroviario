using System.Windows;
using System.Windows.Input;
using Inventario.Desktop.ViewModels;

namespace Inventario.Desktop.Views
{
    public partial class BuscarMaterialWindow : Window
    {
        public BuscarMaterialWindow(BuscarMaterialViewModel viewModel)
        {
            InitializeComponent();
            DataContext = viewModel;

            viewModel.MaterialCreadoYSeleccionado += () =>
            {
                if (viewModel.MaterialSeleccionado == null)
                    return;

                // DialogResult solo funciona si la ventana se abrió con ShowDialog()
                if (System.Windows.Interop.ComponentDispatcher.IsThreadModal)
                {
                    DialogResult = true;
                }
                else
                {
                    Close();
                }
            };
        }

        private void BtnSeleccionar_Click(object sender, RoutedEventArgs e)
        {
            ConfirmarSeleccion();
        }

        private void DataGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            ConfirmarSeleccion();
        }

        private void ConfirmarSeleccion()
        {
            if (DataContext is BuscarMaterialViewModel vm && vm.MaterialSeleccionado != null)
            {
                if (System.Windows.Interop.ComponentDispatcher.IsThreadModal)
                {
                    DialogResult = true;
                }
                else
                {
                    Close();
                }
            }
            else
            {
                MessageBox.Show("Selecciona un material de la lista.", "Aviso", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }
    }
}