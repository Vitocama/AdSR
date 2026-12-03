using AdSR.Common;
using AdSR.DatiMarsau;
using AdSR.Models;
using AdSR.ModificaControl;
using AdSR.OpenPDFControl;
using AdSR.ServiceRepository;
using AdSR.StampaControl;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;

namespace AdSR.MarsauControl
{
    /// <summary>
    /// ViewModel della schermata principale dei Marsau (tabella PROTOCOLLI).
    /// Gestisce: elenco e ricerca, inserimento di un nuovo Marsau, apertura delle
    /// finestre figlie (dati, modifica, stampa, trasmissione, documenti) e backup.
    /// </summary>
    public class MarsauViewModel : INotifyPropertyChanged
    {
        #region Campi

        private readonly IProtocolliRepository _protocolliRepository;

        private ObservableCollection<Protocolli> _marsauLista;
        private ObservableCollection<Protocolli> _marsauFiltratiLista;
        private Protocolli _marsauSelezionato;
        private Protocolli _nuovoMarsau;
        private string _filtroRicerca = string.Empty;
        private bool _isFormVisible;
        private bool _backupInCorso;

        #endregion

        #region Comandi

        // Ricerca e navigazione
        public ICommand SearchCommand { get; }
        public ICommand HomeCommand { get; }

        // Form di inserimento
        public ICommand AggiungiCommand { get; }
        public ICommand SalvaCommand { get; }
        public ICommand AnnullaCommand { get; }

        // Azioni sul Marsau selezionato (abilitate solo se c'è una selezione)
        public ICommand apriDatiMarsau { get; }          // nome lasciato invariato: è usato nello XAML
        public ICommand OpenModificaCommand { get; }
        public ICommand OpenCartellaCommand { get; }
        public ICommand StampaCommand { get; }
        public ICommand TrasmissioneCommand { get; }

        // Backup
        public RelayCommand BackupCommand { get; }

        #endregion

        #region Costruttore

        public MarsauViewModel(IProtocolliRepository protocolliRepository)
        {
            _protocolliRepository = protocolliRepository
                ?? throw new ArgumentNullException(nameof(protocolliRepository));

            NuovoMarsau = new Protocolli();
            CaricaDati();

            // Ricerca e navigazione
            SearchCommand = new RelayCommand(Filter);
            HomeCommand = new RelayCommand(TornaHome);

            // Form di inserimento
            AggiungiCommand = new RelayCommand(Aggiungi);
            SalvaCommand = new RelayCommand(Salva);
            AnnullaCommand = new RelayCommand(Annulla);

            // Azioni sul selezionato
            apriDatiMarsau = new RelayCommand(ApriDatiMarsau, HaSelezione);
            OpenModificaCommand = new RelayCommand(ApriModifica, HaSelezione);
            OpenCartellaCommand = new RelayCommand(ApriCartella, HaSelezione);
            StampaCommand = new RelayCommand(Stampa, HaSelezione);
            TrasmissioneCommand = new RelayCommand(Trasmissione, HaSelezione);

            // Backup
            BackupCommand = new RelayCommand(OnBackup, CanEseguiBackup);
        }

        #endregion

        #region Proprietà

        /// <summary>Tutti i Marsau letti dal database.</summary>
        public ObservableCollection<Protocolli> MarsauLista
        {
            get => _marsauLista;
            set => SetProperty(ref _marsauLista, value);
        }

        /// <summary>Marsau mostrati nella lista (dopo il filtro di ricerca).</summary>
        public ObservableCollection<Protocolli> MarsauFiltratiLista
        {
            get => _marsauFiltratiLista;
            set => SetProperty(ref _marsauFiltratiLista, value);
        }

        /// <summary>Testo digitato nella casella di ricerca.</summary>
        public string FiltroRicerca
        {
            get => _filtroRicerca;
            set => SetProperty(ref _filtroRicerca, value);
        }

        /// <summary>Marsau selezionato nella lista (null = nessun dettaglio mostrato).</summary>
        public Protocolli MarsauSelezionato
        {
            get => _marsauSelezionato;
            set
            {
                if (SetProperty(ref _marsauSelezionato, value))
                    CommandManager.InvalidateRequerySuggested();   // aggiorna i pulsanti che richiedono una selezione
            }
        }

        /// <summary>True quando il form di inserimento è aperto.</summary>
        public bool IsFormVisible
        {
            get => _isFormVisible;
            set => SetProperty(ref _isFormVisible, value);
        }

        /// <summary>Record su cui lavora il form di inserimento.</summary>
        public Protocolli NuovoMarsau
        {
            get => _nuovoMarsau;
            set
            {
                if (SetProperty(ref _nuovoMarsau, value))
                    RaisePropertyChanged(nameof(CartellaPath));    // CartellaPath dipende da NuovoMarsau
            }
        }

        /// <summary>Percorso cartella del nuovo Marsau (scorciatoia per il binding del form).</summary>
        public string CartellaPath
        {
            get => NuovoMarsau?.Cartella;
            set
            {
                if (NuovoMarsau != null && NuovoMarsau.Cartella != value)
                {
                    NuovoMarsau.Cartella = value;
                    RaisePropertyChanged();
                }
            }
        }

        /// <summary>True mentre il backup è in esecuzione (disabilita il pulsante).</summary>
        public bool BackupInCorso
        {
            get => _backupInCorso;
            set
            {
                if (SetProperty(ref _backupInCorso, value))
                    CommandManager.InvalidateRequerySuggested();
            }
        }

        #endregion

        #region Caricamento dati

        /// <summary>Legge tutti i Marsau dal database e riapplica il filtro corrente.</summary>
        private void CaricaDati()
        {
            MarsauLista = new ObservableCollection<Protocolli>(_protocolliRepository.ProtocolliGetAll());
            Filter();
        }

        /// <summary>
        /// Ricarica la lista dopo una modifica, mantenendo il filtro di ricerca
        /// e il record selezionato (chiave: Marsau).
        /// </summary>
        private void RicaricaLista()
        {
            string chiave = MarsauSelezionato?.Marsau;

            CaricaDati();

            if (chiave != null)
                MarsauSelezionato = MarsauLista.FirstOrDefault(p => p.Marsau == chiave);
        }

        #endregion

        #region Ricerca

        /// <summary>Filtra la lista su tutti i campi principali (senza distinzione maiuscole/minuscole).</summary>
        private void Filter()
        {
            if (MarsauLista == null)
                return;

            string filtro = FiltroRicerca?.Trim();

            IEnumerable<Protocolli> risultati = string.IsNullOrEmpty(filtro)
                ? MarsauLista
                : MarsauLista.Where(p => Corrisponde(p, filtro));

            // Una sola sostituzione invece di Clear + tanti Add (un solo aggiornamento della UI)
            MarsauFiltratiLista = new ObservableCollection<Protocolli>(risultati);
        }

        private static bool Corrisponde(Protocolli p, string filtro)
        {
            return Contiene(p.Marsau, filtro) || Contiene(p.Rdo, filtro) ||
                   Contiene(p.Atto, filtro) || Contiene(p.Contratto, filtro) ||
                   Contiene(p.Importo, filtro) || Contiene(p.Note, filtro) ||
                   Contiene(p.Ditta, filtro) || Contiene(p.Argomento, filtro) ||
                   Contiene(p.Lotto, filtro) || Contiene(p.Capitolo, filtro) ||
                   Contiene(p.PdC, filtro) || Contiene(p.PdG, filtro) ||
                   Contiene(p.Rup, filtro) || Contiene(p.Dec, filtro);
        }

        private static bool Contiene(string testo, string filtro)
        {
            return testo != null && testo.IndexOf(filtro, StringComparison.CurrentCultureIgnoreCase) >= 0;
        }

        #endregion

        #region Navigazione

        /// <summary>Torna alla vista iniziale: chiude il form e deseleziona.</summary>
        private void TornaHome()
        {
            // Se il form di inserimento è aperto, chiede conferma per non perdere i dati
            if (IsFormVisible && !Conferma(
                    "Il form di inserimento è aperto: i dati non salvati andranno persi.\nContinuare?"))
                return;

            ChiudiForm();
            MarsauSelezionato = null;   // nasconde i dettagli e deseleziona la ListBox
        }

        #endregion

        #region Inserimento nuovo Marsau

        private void Aggiungi()
        {
            IsFormVisible = true;
        }

        private void Annulla()
        {
            ChiudiForm();
        }

        private void ChiudiForm()
        {
            IsFormVisible = false;
            NuovoMarsau = new Protocolli();   // svuota i campi del form
        }

        private void Salva()
        {
            if (string.IsNullOrWhiteSpace(NuovoMarsau.Marsau) &&
                string.IsNullOrWhiteSpace(NuovoMarsau.Rdo) &&
                string.IsNullOrWhiteSpace(NuovoMarsau.Atto))
            {
                MarinaMessageBox.Show("Inserisci almeno Marsau, RDO o Atto!", "Avviso",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                // Si inserisce una copia: se il salvataggio fallisce il form resta intatto
                // (il suffisso casuale non si accumula ai tentativi successivi)
                var nuovo = CreaProtocolloDaForm(NuovoMarsau);
                _protocolliRepository.ProtocolliInsert(nuovo);

                ChiudiForm();
                RicaricaLista();

                MarinaMessageBox.Show("Marsau salvato con successo!", "Successo",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MostraErrore("Errore durante il salvataggio", ex);
            }
        }

        /// <summary>
        /// Crea il record da inserire a partire dai dati del form:
        /// aggiunge alla chiave Marsau un suffisso casuale di 5 caratteri e normalizza Giorni.
        /// </summary>
        private static Protocolli CreaProtocolloDaForm(Protocolli f)
        {
            string suffisso = Guid.NewGuid().ToString("N").Substring(0, 5).ToUpper();

            return new Protocolli
            {
                Marsau = $"{f.Marsau}-{suffisso}",
                MarsauData = f.MarsauData,
                Ditta = f.Ditta,
                Rdo = f.Rdo,
                Argomento = f.Argomento,
                Atto = f.Atto,
                Contratto = f.Contratto,
                DataIntroduzione = f.DataIntroduzione,
                Richiesta = f.Richiesta,
                Lotto = f.Lotto,
                Capitolo = f.Capitolo,
                Importo = f.Importo,
                Giorni = NormalizzaGiorni(f.Giorni),
                Ric = f.Ric,
                Dec = f.Dec,
                Rup = f.Rup,
                AA = f.AA,
                Ad = f.Ad,
                Forniture = f.Forniture,
                Siga45 = f.Siga45,
                Cre = f.Cre,
                DataCre = f.DataCre,
                Josh = f.Josh,
                Ddt = f.Ddt,
                DataDdt = f.DataDdt,
                Pervenuto = f.Pervenuto,
                Ddt2 = f.Ddt2,
                DataDdt2 = f.DataDdt2,
                Pervenuto2 = f.Pervenuto2,
                Ddt3 = f.Ddt3,
                DataDdt3 = f.DataDdt3,
                Pervenuto3 = f.Pervenuto3,
                Trasmesso = f.Trasmesso,
                Fattura = f.Fattura,
                DataFattura = f.DataFattura,
                ImportoFattura = f.ImportoFattura,
                Bdc = f.Bdc,
                DataBdc = f.DataBdc,
                Collaudo = f.Collaudo,
                PdC = f.PdC,
                PdG = f.PdG,
                Cartella = f.Cartella,
                Note = f.Note,
                Magazzino= f.Magazzino,
                Iva= f.Iva,
            };
        }

        /// <summary>Se Giorni contiene una data ("gg/mm/aaaa ..."), tiene solo "gg.mm.aaaa".</summary>
        private static string NormalizzaGiorni(string giorni)
        {
            if (!string.IsNullOrWhiteSpace(giorni) && giorni.Length >= 10)
                return giorni.Substring(0, 10).Replace("/", ".");

            return giorni;
        }

        #endregion

        #region Finestre figlie (sul Marsau selezionato)

        private bool HaSelezione() => MarsauSelezionato != null;

        /// <summary>Apre la scheda dati del Marsau; alla chiusura ricarica la lista.</summary>
        private void ApriDatiMarsau()
        {
            if (!HaSelezione())
            {
                MarinaMessageBox.Show("Nessun Marsau selezionato!");
                return;
            }

            var view = new DatiMarsauView();
            var vm = new DatiMarsauViewModel(_protocolliRepository);
            vm.SetWindow(view);
            vm.SetMarsau(MarsauSelezionato);

            view.DataContext = vm;
            view.Owner = FinestraAttiva();
            view.ShowDialog();

            RicaricaLista();   // mostra eventuali modifiche
        }

        /// <summary>Apre la finestra di modifica (il VM lavora su una copia).</summary>
        private void ApriModifica()
        {
            if (!HaSelezione())
                return;

            var view = new ModificaView();
            var vm = new ModificaViewModel(_protocolliRepository);
            vm.SetWindow(view);                 // necessario per chiudere da Salva/Annulla
            vm.SetMarsau(MarsauSelezionato);

            view.DataContext = vm;
            view.Owner = FinestraAttiva();
            view.ShowDialog();

            // Se si è salvato l'originale è aggiornato (anche la chiave Marsau):
            // ricarica mantenendo il record selezionato
            RicaricaLista();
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
                    Owner = FinestraAttiva()
                };
                view.ShowDialog();
            }
            catch (Exception ex)
            {
                MostraErrore("Impossibile aprire il visualizzatore documenti", ex);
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

            stampaWindow.Owner = FinestraAttiva();
            stampaWindow.ShowDialog();
        }

        #endregion

        #region Backup

        private bool CanEseguiBackup() => !BackupInCorso;

        // async void solo perché è il gestore di un comando: le eccezioni vanno gestite qui,
        // altrimenti chiuderebbero l'applicazione
        private async void OnBackup()
        {
            BackupInCorso = true;
            try
            {
                await EseguiBackupAsync();
            }
            catch (Exception ex)
            {
                MostraErrore("Errore durante il backup", ex);
            }
            finally
            {
                BackupInCorso = false;
            }
        }

        // TODO: implementare il backup reale (copia del file SQLite)
        private Task EseguiBackupAsync()
        {
            MarinaMessageBox.Show("Backup in corso... (simulazione)\nIL METODO NON È IMPLEMENTATO",
                "Backup", MessageBoxButton.OK, MessageBoxImage.Information);
            return Task.CompletedTask;
        }

        #endregion

        #region Utilità

        /// <summary>Finestra proprietaria per le finestre figlie: quella attiva (MarsauView).</summary>
        private static Window FinestraAttiva()
        {
            return Application.Current.Windows.OfType<Window>().FirstOrDefault(w => w.IsActive)
                   ?? Application.Current.MainWindow;
        }

        private static bool Conferma(string messaggio)
        {
            return MarinaMessageBox.Show(messaggio, "Conferma",
                       MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes;
        }

        /// <summary>Mostra il messaggio dell'eccezione, con il dettaglio interno se presente.</summary>
        private static void MostraErrore(string titolo, Exception ex)
        {
            string messaggio = $"{titolo}:\n{ex.Message}";
            if (ex.InnerException != null)
                messaggio += "\n\nDettaglio: " + ex.InnerException.Message;

            MarinaMessageBox.Show(messaggio, "Errore", MessageBoxButton.OK, MessageBoxImage.Error);
        }

        #endregion

        #region INotifyPropertyChanged

        public event PropertyChangedEventHandler PropertyChanged;

        protected void RaisePropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        /// <summary>Assegna il campo e notifica solo se il valore è cambiato.</summary>
        protected bool SetProperty<T>(ref T campo, T valore, [CallerMemberName] string propertyName = null)
        {
            if (EqualityComparer<T>.Default.Equals(campo, valore))
                return false;

            campo = valore;
            RaisePropertyChanged(propertyName);
            return true;
        }

        #endregion
    }
}