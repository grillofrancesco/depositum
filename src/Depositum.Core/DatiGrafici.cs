using System;
using System.Collections.Generic;
using System.Linq;

namespace Depositum.Core
{
    /// <summary>Intervallo di tempo mostrato dal grafico a linee, contato all'indietro dall'ultima rilevazione.</summary>
    public enum FinestraTemporale { Tutto, UnMese, SeiMesi, UnAnno, CinqueAnni }

    /// <summary>
    /// Una linea del grafico: i valori di un deposito, uno per ogni data di <see cref="DatiLinee.Date"/>
    /// (<c>null</c> dove il deposito non compare). <paramref name="IndiceColore"/> è la posizione del
    /// deposito tra tutti i nomi dello storico e decide il suo colore.
    /// </summary>
    public sealed record SerieDeposito(string Nome, int IndiceColore, IReadOnlyList<int?> Valori);

    /// <summary>Tutto ciò che serve per disegnare il grafico a linee.</summary>
    public sealed record DatiLinee(
        IReadOnlyList<DateOnly> Date,
        IReadOnlyList<SerieDeposito> Serie,
        double MinimoAsse,
        double MassimoAsse);

    /// <summary>
    /// Preparazione dei dati per i grafici: nessuna dipendenza dall'interfaccia.
    /// </summary>
    public static class DatiGrafici
    {
        // L'asse verticale arriva a 1,6 volte la media dei valori; se così taglierebbe
        // il valore più alto, arriva a 1,4 volte quel valore.
        private const float MoltiplicatoreMedia = 1.6f;
        private const float MoltiplicatoreMassimo = 1.4f;

        /// <summary>Prima data inclusa nella finestra; <c>null</c> se la finestra è tutto lo storico.</summary>
        public static DateOnly? InizioFinestra(FinestraTemporale finestra, DateOnly ultimaData) => finestra switch
        {
            FinestraTemporale.UnMese => ultimaData.AddMonths(-1),
            FinestraTemporale.SeiMesi => ultimaData.AddMonths(-6),
            FinestraTemporale.UnAnno => ultimaData.AddYears(-1),
            FinestraTemporale.CinqueAnni => ultimaData.AddYears(-5),
            _ => null
        };

        /// <summary>Nomi di tutti i depositi comparsi nelle rilevazioni, nell'ordine in cui compaiono, senza distinzione tra maiuscole e minuscole.</summary>
        public static List<string> NomiDepositi(IEnumerable<Rilevazione> rilevazioni) =>
            rilevazioni.SelectMany(r => r.Depositi.Keys)
                .Distinct(StringComparer.OrdinalIgnoreCase).ToList();

        /// <summary>Depositi della rilevazione che l'utente ha scelto di vedere, nell'ordine della rilevazione.</summary>
        public static List<KeyValuePair<string, int>> DepositiVisibili(Rilevazione rilevazione, IReadOnlySet<string> depositiVisibili) =>
            rilevazione.Depositi.Where(kv => depositiVisibili.Contains(kv.Key)).ToList();

        // Stime per le etichette dell'istogramma, in proporzione alla dimensione del testo:
        // larghezza media di un carattere e altezza di una riga.
        private const double LarghezzaCarattere = 0.6;
        private const double AltezzaRiga = 1.4;
        private const double MargineEtichetta = 8;

        /// <summary>Numero massimo di caratteri di un nome inclinato sotto una barra.</summary>
        public const int CaratteriEtichettaBreve = 12;

        /// <summary>
        /// Inclinazione in gradi dei nomi sotto le barre: 0 se stanno in orizzontale,
        /// -45 se stanno inclinati senza toccarsi, altrimenti -90 (verticali).
        /// </summary>
        /// <param name="nomi">Nomi delle barre, almeno uno.</param>
        /// <param name="larghezzaBarre">Spazio orizzontale occupato dalle barre.</param>
        /// <param name="dimensioneTesto">Dimensione del testo delle etichette.</param>
        public static int RotazioneEtichette(IReadOnlyCollection<string> nomi, double larghezzaBarre, double dimensioneTesto)
        {
            if (nomi.Count == 0) return 0;

            double spazioPerBarra = larghezzaBarre / nomi.Count;
            double nomePiuLungo = nomi.Max(n => n.Length) * dimensioneTesto * LarghezzaCarattere;
            if (nomePiuLungo + MargineEtichetta <= spazioPerBarra)
                return 0;

            // Due etichette inclinate di 45° distano tra loro lo spazio della barra per sin 45°.
            if (spazioPerBarra * Math.Sin(Math.PI / 4) >= dimensioneTesto * AltezzaRiga)
                return -45;

            return -90;
        }

        /// <summary>Il nome, accorciato con i puntini se supera <see cref="CaratteriEtichettaBreve"/> caratteri.</summary>
        public static string EtichettaBreve(string nome) =>
            nome.Length <= CaratteriEtichettaBreve ? nome : nome[..(CaratteriEtichettaBreve - 1)].TrimEnd() + "…";

        /// <summary>Estremi dell'asse verticale dell'istogramma per i valori indicati (almeno uno).</summary>
        public static (double Minimo, double Massimo) LimitiIstogramma(IReadOnlyCollection<int> valori) =>
            (Math.Min(0, valori.Min()), Math.Max(1, valori.Max()) * MoltiplicatoreMassimo);

        /// <summary>
        /// Prepara il grafico a linee.
        /// </summary>
        /// <param name="rilevazioni">Rilevazioni ordinate per data, almeno una.</param>
        /// <param name="finestra">Intervallo da mostrare.</param>
        /// <param name="depositiVisibili">Nomi dei depositi scelti dall'utente.</param>
        /// <returns><c>null</c> se nell'intervallo non c'è alcun valore dei depositi scelti.</returns>
        public static DatiLinee? PreparaLinee(
            IReadOnlyList<Rilevazione> rilevazioni,
            FinestraTemporale finestra,
            IReadOnlySet<string> depositiVisibili)
        {
            DateOnly? inizio = InizioFinestra(finestra, rilevazioni[^1].Data);
            var visibili = rilevazioni.Where(r => inizio is null || r.Data >= inizio.Value).ToList();

            // I nomi si contano su tutto lo storico, non solo sulla finestra:
            // così il colore di un deposito non cambia al cambiare dell'intervallo.
            var nomi = NomiDepositi(rilevazioni);

            var valoriPerDeposito = new Dictionary<string, int?[]>(StringComparer.OrdinalIgnoreCase);
            foreach (string nome in nomi)
            {
                if (depositiVisibili.Contains(nome))
                    valoriPerDeposito[nome] = new int?[visibili.Count];
            }

            long sommaValori = 0;
            int massimoValore = int.MinValue;
            int minimoValore = int.MaxValue;
            int numeroValori = 0;
            for (int indiceRilevazione = 0; indiceRilevazione < visibili.Count; indiceRilevazione++)
            {
                foreach (var deposito in visibili[indiceRilevazione].Depositi)
                {
                    if (!valoriPerDeposito.TryGetValue(deposito.Key, out var valori))
                        continue;

                    valori[indiceRilevazione] = deposito.Value;
                    sommaValori += deposito.Value;
                    numeroValori++;
                    if (deposito.Value > massimoValore)
                        massimoValore = deposito.Value;
                    if (deposito.Value < minimoValore)
                        minimoValore = deposito.Value;
                }
            }

            var serie = new List<SerieDeposito>();
            for (int indiceColore = 0; indiceColore < nomi.Count; indiceColore++)
            {
                string nome = nomi[indiceColore];
                if (!valoriPerDeposito.TryGetValue(nome, out var valori) || valori.All(v => v is null))
                    continue;

                serie.Add(new SerieDeposito(nome, indiceColore, valori));
            }

            if (serie.Count == 0 || numeroValori == 0)
                return null;

            double mediaValori = (double)sommaValori / numeroValori;
            double valoreMassimoAsse = mediaValori * MoltiplicatoreMedia;
            if (valoreMassimoAsse < massimoValore)
                valoreMassimoAsse = massimoValore * MoltiplicatoreMassimo;

            return new DatiLinee(
                visibili.Select(r => r.Data).ToList(),
                serie,
                Math.Min(0, minimoValore),
                Math.Max(1, valoreMassimoAsse));
        }
    }
}
