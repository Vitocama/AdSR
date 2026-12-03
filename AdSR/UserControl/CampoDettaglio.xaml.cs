using System.Windows;
using System.Windows.Controls;

namespace AdSR.Controls
{
    /// <summary>
    /// Campo in sola lettura con etichetta, per le viste di dettaglio.
    /// </summary>
    public partial class CampoDettaglio : UserControl
    {
        public CampoDettaglio()
        {
            InitializeComponent();
        }

        public static readonly DependencyProperty EtichettaProperty =
            DependencyProperty.Register(nameof(Etichetta), typeof(string),
                typeof(CampoDettaglio), new PropertyMetadata(string.Empty));

        public string Etichetta
        {
            get => (string)GetValue(EtichettaProperty);
            set => SetValue(EtichettaProperty, value);
        }

        public static readonly DependencyProperty ValoreProperty =
            DependencyProperty.Register(nameof(Valore), typeof(object),
                typeof(CampoDettaglio), new PropertyMetadata(null));

        public object Valore
        {
            get => GetValue(ValoreProperty);
            set => SetValue(ValoreProperty, value);
        }

        public static readonly DependencyProperty AltezzaCampoProperty =
            DependencyProperty.Register(nameof(AltezzaCampo), typeof(double),
                typeof(CampoDettaglio), new PropertyMetadata(double.NaN)); // NaN = Auto

        public double AltezzaCampo
        {
            get => (double)GetValue(AltezzaCampoProperty);
            set => SetValue(AltezzaCampoProperty, value);
        }

        public static readonly DependencyProperty MultilineaProperty =
            DependencyProperty.Register(nameof(Multilinea), typeof(bool),
                typeof(CampoDettaglio), new PropertyMetadata(false));

        public bool Multilinea
        {
            get => (bool)GetValue(MultilineaProperty);
            set => SetValue(MultilineaProperty, value);
        }
    }
}