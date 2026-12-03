using AdSR.Common;
using AdSR.Models;
using AdSR.ServiceRepository;
using Microsoft.Win32;
using System;
using System.ComponentModel;
using System.IO;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Input;

namespace AdSR.ModificaControl
{
    /// <summary>
    /// ViewModel della finestra di modifica di un Marsau.
    /// La view lavora su una COPIA del record: l'originale viene aggiornato solo su Salva,
    /// quindi Annulla (o la chiusura della finestra) non lascia modifiche a metà.
    /// </summary>
    public class ModificaViewModel : INotifyPropertyChanged
    {
        #region Campi

        private readonly IProtocolliRepository _protocolliRepository;
        private Window _window;

        // Oggetto originale (eventualmente tracciato da EF): viene toccato solo su Salva
        private Protocolli _originale;

        // Copia di lavoro su cui agiscono i binding della view
        private Protocolli _marsauSelezionato;

        #endregion

        #region Costruttore e inizializzazione

        public ModificaViewModel(IProtocolliRepository protocolliRepository)
        {
            _protocolliRepository = protocolliRepository
                ?? throw new ArgumentNullException(nameof(protocolliRepository));

            SalvaCommand = new RelayCommand(Salva);
            AnnullaCommand = new RelayCommand(Annulla);
            SfogliaCartellaCommand = new RelayCommand(SfogliaCartella, CanSfogliaCartella);
        }

        /// <summary>Finestra da chiudere dopo Salva/Annulla.</summary>
        public void SetWindow(Window window)
        {
            _window = window;
        }

        /// <summary>Imposta il record da modificare: la view riceve una copia.</summary>
        public void SetMarsau(Protocolli marsau)
        {
            if (marsau == null)
                return;

            _originale = marsau;
            MarsauSelezionato = marsau.Clona();
        }

        #endregion

        #region Proprietà

        /// <summary>Copia di lavoro mostrata e modificata nella view.</summary>
        public Protocolli MarsauSelezionato
        {
            get => _marsauSelezionato;
            set
            {
                if (_marsauSelezionato == value)
                    return;

                _marsauSelezionato = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(Argomento));
            }
        }

        /// <summary>Argomento della copia di lavoro (scorciatoia per il binding).</summary>
        public string Argomento
        {
            get => _marsauSelezionato?.Argomento;
            set
            {
                if (_marsauSelezionato != null && _marsauSelezionato.Argomento != value)
                {
                    _marsauSelezionato.Argomento = value;
                    OnPropertyChanged();
                }
            }
        }

        #endregion

        #region Comandi

        public ICommand SalvaCommand { get; }
        public ICommand AnnullaCommand { get; }
        public ICommand SfogliaCartellaCommand { get; }

        #endregion

        #region Salva / Annulla

        private void Salva()
        {
            if (MarsauSelezionato == null || _originale == null)
                return;

            // Copia di sicurezza: se il salvataggio fallisce, l'originale torna com'era
            // (altrimenti la lista principale mostrerebbe modifiche mai salvate)
            var backup = _originale.Clona();

            try
            {
                _originale.CopiaValoriDa(MarsauSelezionato);
                _protocolliRepository.ProtocolliUpdate(_originale);

                MarinaMessageBox.Show("Modifiche salvate correttamente.", "Successo",
                    MessageBoxButton.OK, MessageBoxImage.Information);

                _window?.Close();
            }
            catch (Exception ex)
            {
                _originale.CopiaValoriDa(backup);

                string messaggio = "Errore durante il salvataggio: " + ex.Message;
                if (ex.InnerException != null)
                    messaggio += "\n\nDettaglio: " + ex.InnerException.Message;

                MarinaMessageBox.Show(messaggio, "Errore",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void Annulla()
        {
            // La copia viene scartata: l'originale resta invariato
            _window?.Close();
        }

        #endregion

        #region Cartella

        private bool CanSfogliaCartella() => MarsauSelezionato != null;

        /// <summary>
        /// Scelta della cartella con OpenFileDialog "trucco" (.NET Framework non ha un
        /// selettore cartelle WPF): l'utente entra nella cartella e preme Apri.
        /// </summary>
        private void SfogliaCartella()
        {
            var dialog = new OpenFileDialog
            {
                Title = "Seleziona la cartella",
                CheckFileExists = false,
                CheckPathExists = true,
                FileName = "Seleziona cartella",
                Filter = "Cartelle|*.none",
                ValidateNames = false
            };

            if (!string.IsNullOrWhiteSpace(MarsauSelezionato.Cartella) &&
                Directory.Exists(MarsauSelezionato.Cartella))
            {
                dialog.InitialDirectory = MarsauSelezionato.Cartella;   // parte dalla cartella attuale
            }

            if (dialog.ShowDialog() != true)
                return;

            string path = Path.GetDirectoryName(dialog.FileName);
            if (string.IsNullOrEmpty(path))
                return;

            MarsauSelezionato.Cartella = path;

            // Protocolli non notifica le modifiche: si rinotifica l'oggetto intero
            // per aggiornare il campo Cartella nella view
            OnPropertyChanged(nameof(MarsauSelezionato));
        }

        #endregion

        #region INotifyPropertyChanged

        public event PropertyChangedEventHandler PropertyChanged;

        protected void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        #endregion
    }
}