using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Reflection;

namespace AdSR.Models
{
    [Table("PROTOCOLLI")]
    public class Protocolli
    {
        // ══════════ DATI IDENTIFICATIVI ══════════
        [Key]
        [Column("MARSAU")]
        public string Marsau { get; set; }

        [Column("MARSAU_DATA")]
        public string MarsauData { get; set; }

        [Column("DITTA")]
        public string Ditta { get; set; }

        [Column("RDO")]
        public string Rdo { get; set; }

        [Column("ARGOMENTO")]
        public string Argomento { get; set; }

        [Column("ATTO")]
        public string Atto { get; set; }

        [Column("CONTRATTO")]
        public string Contratto { get; set; }

        [Column("DATA_INTRODUZIONE")]
        public string DataIntroduzione { get; set; }

        // ══════════ ATTI DI RIFERIMENTO ══════════
        [Column("AA")]
        public string AA { get; set; }

        [Column("DEC")]
        public string Dec { get; set; }

        [Column("RUP")]
        public string Rup { get; set; }

        [Column("AD")]
        public string Ad { get; set; }

        [Column("CAPITOLO")]
        public string Capitolo { get; set; }

        // ══════════ RICHIESTA E IMPORTI ══════════
        [Column("RICHIESTA")]
        public string Richiesta { get; set; }

        [Column("LOTTO")]
        public string Lotto { get; set; }

        [Column("IMPORTO")]
        public string Importo { get; set; }

        [Column("GIORNI")]
        public string Giorni { get; set; }

        [Column("RIC")]
        public string Ric { get; set; }

        // ══════════ FORNITURE E SISTEMA ══════════
        [Column("FORNITURE")]
        public string Forniture { get; set; }

        [Column("SIGA45")]
        public string Siga45 { get; set; }

        [Column("FORNITURA_PARZIALE")]
        public string FornituraParziale { get; set; }

        [Column("FORNITURA_COMPLETA")]
        public string FornituraCompleta { get; set; }

        // ══════════ CRE / DDT / JOSH ══════════
        [Column("CRE")]
        public string Cre { get; set; }

        [Column("DATA_CRE")]
        public string DataCre { get; set; }

        [Column("JOSH")]
        public string Josh { get; set; }

        [Column("DDT")]
        public string Ddt { get; set; }

        [Column("DATA_DDT")]
        public string DataDdt { get; set; }

        [Column("DATA_PERVENUTO")]
        public string Pervenuto { get; set; }

        [Column("DDT_2")]
        public string Ddt2 { get; set; }

        [Column("DATA_DDT_2")]
        public string DataDdt2 { get; set; }

        [Column("DATA_PERVENUTO_2")]
        public string Pervenuto2 { get; set; }

        [Column("DDT_3")]
        public string Ddt3 { get; set; }

        [Column("DATA_DDT_3")]
        public string DataDdt3 { get; set; }

        [Column("DATA_PERVENUTO_3")]
        public string Pervenuto3 { get; set; }

        [Column("TRASMESSO")]
        public string Trasmesso { get; set; }

        // ══════════ FATTURAZIONE ══════════
        [Column("FATTURA")]
        public string Fattura { get; set; }

        [Column("DATA_FATTURA")]
        public string DataFattura { get; set; }

        [Column("IMPORTO_FATTURA")]
        public string ImportoFattura { get; set; }

        // ══════════ BDC / COLLAUDO ══════════
        [Column("BDC")]
        public string Bdc { get; set; }

        [Column("DATA_BDC")]
        public string DataBdc { get; set; }

        [Column("COLLAUDO")]
        public string Collaudo { get; set; }

        [Column("DATA_COLLAUDO")]
        public string DataCollaudo { get; set; }

        // ══════════ PROTOCOLLO ══════════
        [Column("PROTOCOLLO")]
        public string Protocollo { get; set; }

        [Column("DATA_PROTOCOLLO")]
        public string DataProtocollo { get; set; }

        // ══════════ ALTRO ══════════
        [Column("PdC")]
        public string PdC { get; set; }

        [Column("PdG")]
        public string PdG { get; set; }

        [Column("CARTELLA")]
        public string Cartella { get; set; }

        [Column("NOTE")]
        public string Note { get; set; }

        [Column("MAGAZZINO")]
        public string Magazzino { get; set; }

        [Column("IVA")]
        public string Iva { get; set; }

        #region Copia

        // Tutte le proprietà pubbliche leggibili e scrivibili del modello.
        // Calcolate una sola volta: un campo aggiunto alla classe viene copiato
        // automaticamente, senza dover aggiornare nessuna lista a mano.
        private static readonly PropertyInfo[] _proprietaCopiabili =
            typeof(Protocolli)
                .GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Where(p => p.CanRead && p.CanWrite && p.GetIndexParameters().Length == 0)
                .ToArray();

        /// <summary>
        /// Restituisce una copia indipendente (tutti i campi, chiave Marsau compresa).
        /// Usata come copia di lavoro nelle finestre di modifica/inserimento.
        /// </summary>
        public Protocolli Clona()
        {
            var copia = new Protocolli();
            copia.CopiaValoriDa(this);
            return copia;
        }

        /// <summary>
        /// Copia in questo oggetto tutti i valori di <paramref name="da"/>,
        /// chiave Marsau compresa (in modifica la chiave può cambiare).
        /// </summary>
        public void CopiaValoriDa(Protocolli da)
        {
            if (da == null)
                throw new ArgumentNullException(nameof(da));

            foreach (var proprieta in _proprietaCopiabili)
                proprieta.SetValue(this, proprieta.GetValue(da));
        }

        #endregion
    }
}