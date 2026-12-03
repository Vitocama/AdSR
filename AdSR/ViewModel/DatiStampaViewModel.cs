using AdSR.Common;
using AdSR.Models;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Input;

namespace AdSR.StampaControl
{
    /// <summary>
    /// Finestra che chiede i dati all'utente prima di stampare.
    /// Collaudo:     Parziale/Completo, numero colli (data introduzione presa dal DB).
    /// Trasmissione: indirizzo, gg, nome firmatario, consegnatario.
    /// Il ViewModel non conosce la Window: per chiudere solleva RichiestaChiusura.
    /// </summary>
    public class DatiStampaViewModel : INotifyPropertyChanged
    {
        private readonly TipoStampa _tipo;

        private string _numeroColli;
        private bool _parziale;
        private string _dataIntroduzione;
        private string _indirizzo;
        private string _giorni;
        private string _nomeFirmatario;
        private string _consegnatario;

        public DatiStampaViewModel(DatiStampa iniziali, TipoStampa tipo)
        {
            _tipo = tipo;

            _numeroColli = iniziali?.NumeroColli ?? "";
            _parziale = iniziali?.Parziale ?? false;
            _dataIntroduzione = string.IsNullOrWhiteSpace(iniziali?.DataIntroduzione)
                                    ? DateTime.Today.ToString("dd/MM/yyyy")
                                    : iniziali.DataIntroduzione;
            _indirizzo = iniziali?.Indirizzo ?? "";
            _giorni = iniziali?.Giorni ?? "";
            _nomeFirmatario = iniziali?.NomeFirmatario ?? "";
            _consegnatario = iniziali?.Consegnatario ?? "";

            ConfermaCommand = new RelayCommand(Conferma);
            AnnullaCommand = new RelayCommand(Annulla);
        }

        // ── Tipo di stampa ──
        public bool IsCollaudo => _tipo == TipoStampa.Collaudo;
        public bool IsTrasmissione => _tipo == TipoStampa.Trasmissione;

        // ── Collaudo ──
        public string NumeroColli
        {
            get => _numeroColli;
            set => SetProperty(ref _numeroColli, value);
        }

        public bool Parziale
        {
            get => _parziale;
            set
            {
                if (SetProperty(ref _parziale, value))
                    OnPropertyChanged(nameof(Completo));
            }
        }

        /// <summary>Opposto di Parziale (per il secondo RadioButton).</summary>
        public bool Completo
        {
            get => !_parziale;
            set => Parziale = !value;
        }

        public string DataIntroduzione
        {
            get => _dataIntroduzione;
            set => SetProperty(ref _dataIntroduzione, value);
        }

        // ── Trasmissione ──
        public string Indirizzo
        {
            get => _indirizzo;
            set => SetProperty(ref _indirizzo, value);
        }

        public string Giorni
        {
            get => _giorni;
            set => SetProperty(ref _giorni, value);
        }

        public string NomeFirmatario
        {
            get => _nomeFirmatario;
            set => SetProperty(ref _nomeFirmatario, value);
        }

        public string Consegnatario
        {
            get => _consegnatario;
            set => SetProperty(ref _consegnatario, value);
        }

        // ── Risultato e comandi ──

        /// <summary>Valori confermati (null se l'utente annulla).</summary>
        public DatiStampa Risultato { get; private set; }

        public ICommand ConfermaCommand { get; }
        public ICommand AnnullaCommand { get; }

        /// <summary>
        /// La View si iscrive e imposta DialogResult (true = conferma, false = annulla).
        /// </summary>
        public event EventHandler<bool> RichiestaChiusura;

        private void Conferma()
        {
            string colliTesto = NumeroColli;

            if (IsCollaudo)
            {
                // Vuoto = 0 colli (la scritta "colli n." non viene stampata)
                string testo = string.IsNullOrWhiteSpace(NumeroColli) ? "0" : NumeroColli.Trim();

                if (!int.TryParse(testo, out int colli) || colli < 0)
                {
                    MarinaMessageBox.Show("Inserisci un numero di colli valido (0 o più).",
                        "Dati stampa", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                colliTesto = colli.ToString();
            }

            Risultato = new DatiStampa
            {
                NumeroColli = colliTesto?.Trim(),
                Parziale = Parziale,
                Completo = Completo,
                DataIntroduzione = DataIntroduzione?.Trim(),
                Indirizzo = Indirizzo?.Trim(),
                Giorni = Giorni?.Trim(),
                NomeFirmatario = NomeFirmatario?.Trim(),
                Consegnatario = Consegnatario?.Trim()
            };

            RichiestaChiusura?.Invoke(this, true);
        }

        private void Annulla()
        {
            Risultato = null;
            RichiestaChiusura?.Invoke(this, false);
        }

        // ── INotifyPropertyChanged ──
        public event PropertyChangedEventHandler PropertyChanged;

        protected bool SetProperty<T>(ref T campo, T valore, [CallerMemberName] string nomeProprieta = null)
        {
            if (EqualityComparer<T>.Default.Equals(campo, valore))
                return false;

            campo = valore;
            OnPropertyChanged(nomeProprieta);
            return true;
        }

        protected void OnPropertyChanged([CallerMemberName] string nomeProprieta = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nomeProprieta));
        }
    }
}