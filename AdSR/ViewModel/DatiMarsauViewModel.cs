using AdSR.Common;
using AdSR.Models;
using AdSR.ModificaControl;
using AdSR.OpenPDFControl;
using AdSR.ServiceRepository;
using AdSR.StampaControl;
using System;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Input;

namespace AdSR.DatiMarsau
{
    /// <summary>
    /// ViewModel della finestra "Dettagli Marsau" (sola lettura).
    /// Da qui si aprono: modifica, cartella documenti, stampa collaudo e trasmissione.
    /// Dopo una modifica il record viene riletto dal database per mostrare i dati aggiornati.
    /// </summary>
    public class DatiMarsauViewModel : INotifyPropertyChanged
    {
        #region Campi

        private readonly IProtocolliRepository _protocolliRepository;
        private Window _window;
        private Protocolli _marsauSelezionato;

        #endregion

        #region Costruttore e inizializzazione

        public DatiMarsauViewModel(IProtocolliRepository protocolliRepository)
        {
            _protocolliRepository = protocolliRepository
                ?? throw new ArgumentNullException(nameof(protocolliRepository));

            ChiudiCommand = new RelayCommand(Chiudi);
            OpenModificaCommand = new RelayCommand(ApriModifica, HaSelezione);
            OpenCartellaCommand = new RelayCommand(ApriCartella, HaSelezione);
            StampaCommand = new RelayCommand(Stampa, HaSelezione);
            TrasmissioneCommand = new RelayCommand(Trasmissione, HaSelezione);
        }

        /// <summary>Finestra della view: owner delle finestre figlie e da chiudere con Chiudi.</summary>
        public void SetWindow(Window window)
        {
            _window = window;
        }

        /// <summary>Imposta il Marsau da mostrare, riletto dal database per avere i dati aggiornati.</summary>
        public void SetMarsau(Protocolli marsau)
        {
            if (marsau == null)
                return;

            Mostra(RileggiDalDatabase(marsau) ?? marsau);
        }

        #endregion

        #region Proprietà

        /// <summary>Record mostrato nella view (tutti i binding sono OneWay).</summary>
        public Protocolli MarsauSelezionato
        {
            get => _marsauSelezionato;
            private set
            {
                if (_marsauSelezionato == value)
                    return;

                _marsauSelezionato = value;
                OnPropertyChanged();
            }
        }

        #endregion

        #region Comandi

        public ICommand ChiudiCommand { get; }         // non usato nella view: utile per un tasto Esc
        public ICommand OpenModificaCommand { get; }
        public ICommand OpenCartellaCommand { get; }
        public ICommand StampaCommand { get; }
        public ICommand TrasmissioneCommand { get; }

        private bool HaSelezione() => MarsauSelezionato != null;

        #endregion

        #region Caricamento dati

        /// <summary>
        /// Rilegge il record dal database (chiave: Marsau). Restituisce null se non lo trova
        /// o se la lettura fallisce: in quel caso si continua a mostrare l'oggetto ricevuto.
        /// </summary>
        private Protocolli RileggiDalDatabase(Protocolli marsau)
        {
            try
            {
                // TODO: con un metodo del repository che legge un solo record
                // (es. ProtocolliGetByMarsau) si evita di caricare tutta la tabella
                return _protocolliRepository.ProtocolliGetAll()
                    .FirstOrDefault(p => p.Marsau == marsau.Marsau);
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// Mostra il record. Notifica sempre, anche se l'istanza è la stessa
        /// (EF restituisce lo stesso oggetto tracciato con i valori aggiornati).
        /// </summary>
        private void Mostra(Protocolli marsau)
        {
            _marsauSelezionato = marsau;
            OnPropertyChanged(nameof(MarsauSelezionato));
            CommandManager.InvalidateRequerySuggested();
        }

        #endregion

        #region Azioni

        /// <summary>Apre la finestra di modifica; alla chiusura rilegge i dati.</summary>
        private void ApriModifica()
        {
            if (!HaSelezione())
                return;

            var view = new ModificaView();
            var vm = new ModificaViewModel(_protocolliRepository);
            vm.SetWindow(view);                 // necessario per chiudere da Salva/Annulla
            vm.SetMarsau(MarsauSelezionato);    // il VM lavora su una copia

            view.DataContext = vm;
            view.Owner = _window;
            view.ShowDialog();

            // Salvato: l'originale è aggiornato. Annullato: è rimasto intatto.
            // In entrambi i casi si rilegge per mostrare lo stato reale del database.
            SetMarsau(MarsauSelezionato);
        }

        /// <summary>Apre il visualizzatore dei documenti della cartella associata.</summary>
        private void ApriCartella()
        {
            if (!HaSelezione())
                return;

            string cartella = MarsauSelezionato.Cartella;

            if (string.IsNullOrWhiteSpace(cartella))
            {
                MarinaMessageBox.Show("Nessun percorso cartella associato a questo protocollo.",
                    "Attenzione", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!Directory.Exists(cartella))
            {
                MarinaMessageBox.Show($"La cartella non esiste o non è raggiungibile:\n{cartella}",
                    "Errore", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            try
            {
                string titolo = new TroncaMarsauConverter()
                    .Convert(MarsauSelezionato.Marsau, typeof(string), null, CultureInfo.CurrentCulture)
                    ?.ToString();

                var view = new OpenPDFView(cartella, $"Documenti Marsau - {titolo}")
                {
                    Owner = _window
                };
                view.ShowDialog();
            }
            catch (Exception ex)
            {
                MarinaMessageBox.Show($"Impossibile aprire il visualizzatore documenti:\n{ex.Message}",
                    "Errore", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>Stampa del collaudo (tipo predefinito di StampaView).</summary>
        private void Stampa() => ApriStampa(null);

        /// <summary>Stampa della lettera di trasmissione.</summary>
        private void Trasmissione() => ApriStampa(TipoStampa.Trasmissione);

        private void ApriStampa(TipoStampa? tipo)
        {
            if (!HaSelezione())
                return;

            var stampaWindow = tipo.HasValue
                ? new StampaView(MarsauSelezionato, tipo.Value)
                : new StampaView(MarsauSelezionato);

            stampaWindow.Owner = _window;
            stampaWindow.ShowDialog();

            // La stampa può aver salvato dati sul record (colli, data introduzione...)
            SetMarsau(MarsauSelezionato);
        }

        private void Chiudi()
        {
            _window?.Close();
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