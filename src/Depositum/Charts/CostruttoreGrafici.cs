using Depositum.Core;
using Depositum.Services;
using LiveChartsCore;
using LiveChartsCore.Defaults;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Painting;
using LiveChartsCore.SkiaSharpView.WinUI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using SkiaSharp;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Depositum.Charts
{
    /// <summary>Tipi di grafico offerti dalla pagina di analisi.</summary>
    public enum TipoGrafico { Istogramma, Linee, Radiale }

    /// <summary>
    /// Costruisce i tre grafici della pagina di analisi a partire da dati già pronti.
    /// Qui c'è solo l'aspetto (serie, assi, colori presi da <see cref="Tema"/>); la scelta di
    /// cosa mostrare è in AnalysisPage e i calcoli sono in <see cref="DatiGrafici"/>.
    /// </summary>
    internal static class CostruttoreGrafici
    {
        /// <summary>Dimensione del testo delle etichette sotto le barre.</summary>
        private const double TestoEtichetteIstogramma = 13;

        /// <summary>Una barra per ogni deposito indicato (almeno uno).</summary>
        /// <param name="depositi">Nome e valore dei depositi da mostrare, nell'ordine delle barre.</param>
        /// <param name="indiciColore">Indice di colore di ogni deposito, da <see cref="Storico.IndiciColore"/>.</param>
        public static void Istogramma(CartesianChart grafico, IReadOnlyList<KeyValuePair<string, int>> depositi, IReadOnlyDictionary<string, int> indiciColore)
        {
            var dati = depositi.Select(kv => new ValoreDeposito(kv.Key, kv.Value)).ToArray();
            var series = new ColumnSeries<ValoreDeposito>
            {
                Values = dati,
                Name = Testi.Get("Grafico_SerieDepositi"),
                Mapping = (item, index) => new(index, item.Valore),
                // Il nome intero è nel riquadro: sotto la barra può essere accorciato.
                XToolTipLabelFormatter = point => point.Model?.Nome ?? string.Empty,
                YToolTipLabelFormatter = point => point.Model is null ? string.Empty : Formati.Importo(point.Model.Valore),
                Fill = new SolidColorPaint(Tema.ColoreGraficoPerDeposito(indiciColore[dati[0].Nome])),
                MaxBarWidth = 38
            };
            // La serie ha un solo colore: ogni barra riceve il proprio quando viene misurata.
            series.PointMeasured += point =>
            {
                if (point.Model is { } item && point.Visual is { } visual)
                {
                    int index = Array.FindIndex(dati, d => ReferenceEquals(d, item));
                    if (index >= 0)
                        visual.Fill = new SolidColorPaint(Tema.ColoreGraficoPerDeposito(indiciColore[item.Nome]));
                }
            };

            var (minimo, massimo) = DatiGrafici.LimitiIstogramma(dati.Select(d => d.Valore).ToArray());

            grafico.Series = new ISeries[] { series };
            grafico.XAxes = new[]
            {
                new Axis
                {
                    LabelsPaint = EtichetteAssi(),
                    TextSize = TestoEtichetteIstogramma,
                    // Un'etichetta per ogni barra, senza che la libreria ne salti qualcuna.
                    MinStep = 1,
                    ForceStepToMin = true
                }
            };
            grafico.YAxes = new[] { new Axis { Labeler = Formati.Importo, MinLimit = minimo, MaxLimit = massimo, LabelsPaint = EtichetteAssi() } };
            AdattaEtichetteIstogramma(grafico, dati.Select(d => d.Nome).ToArray());
            ColoraSuggerimenti(grafico);
        }

        /// <summary>
        /// Sceglie inclinazione e lunghezza dei nomi sotto le barre in base allo spazio disponibile,
        /// perché non si sovrappongano. Da richiamare quando cambia la larghezza del grafico.
        /// </summary>
        public static void AdattaEtichetteIstogramma(CartesianChart grafico, IReadOnlyList<string> nomi)
        {
            if (grafico.XAxes?.FirstOrDefault() is not Axis asse) return;

            // Il grafico può essere ancora nascosto: conta la larghezza del contenitore.
            double larghezza = grafico.Parent is FrameworkElement contenitore && contenitore.ActualWidth > 0
                ? contenitore.ActualWidth
                : grafico.ActualWidth;
            // Tolto lo spazio approssimativo delle cifre dell'asse verticale.
            double larghezzaBarre = Math.Max(0, larghezza - LarghezzaAsseVerticale);

            int rotazione = DatiGrafici.RotazioneEtichette(nomi, larghezzaBarre, TestoEtichetteIstogramma);
            asse.LabelsRotation = rotazione;
            asse.Labels = rotazione == 0
                ? nomi.ToArray()
                : nomi.Select(DatiGrafici.EtichettaBreve).ToArray();
        }

        /// <summary>Spazio stimato occupato dalle cifre dell'asse verticale, a sinistra delle barre.</summary>
        private const double LarghezzaAsseVerticale = 80;

        /// <summary>Una linea per ogni deposito, con le date sull'asse orizzontale.</summary>
        public static void Linee(CartesianChart grafico, DatiLinee dati)
        {
            double[] dateOa = dati.Date.Select(InAscissa).ToArray();

            var series = new List<ISeries>();
            foreach (SerieDeposito serieDeposito in dati.Serie)
            {
                string nome = serieDeposito.Nome;
                var punti = serieDeposito.Valori
                    .Select((valore, indice) => valore is int v ? new ObservablePoint(dateOa[indice], v) : null)
                    .ToArray();

                SKColor colore = Tema.ColoreGraficoPerDeposito(serieDeposito.IndiceColore);
                series.Add(new LineSeries<ObservablePoint?>
                {
                    Name = nome,
                    Values = punti,
                    Fill = null,
                    GeometrySize = 9,
                    Stroke = new SolidColorPaint(colore, 3),
                    GeometryFill = new SolidColorPaint(colore),
                    // Intestazione del riquadro: la data della rilevazione.
                    XToolTipLabelFormatter = p => Formati.Data(DaAscissa(p.Coordinate.SecondaryValue)),
                    YToolTipLabelFormatter = p => p.Model is { X: double, Y: double y }
                        ? Formati.Importo(y)
                        : nome
                });
            }

            grafico.Series = series;
            grafico.XAxes = new[]
            {
                new Axis
                {
                    Labeler = _ => string.Empty,
                    CustomSeparators = dateOa.Distinct().ToArray()
                }
            };
            grafico.YAxes = new[]
            {
                new Axis
                {
                    Labeler = Formati.Importo,
                    LabelsPaint = EtichetteAssi(),
                    SeparatorsPaint = new SolidColorPaint(Tema.GrigliaGrafico),
                    ZeroPaint = new SolidColorPaint(Tema.GrigliaGrafico),
                    MinLimit = dati.MinimoAsse,
                    MaxLimit = dati.MassimoAsse
                }
            };
            // Riserva 12 px dentro l'area del grafico a destra e in basso.
            // I lati degli assi restano automatici per mantenere l'allineamento.
            grafico.DrawMargin = new LiveChartsCore.Measure.Margin(
                LiveChartsCore.Measure.Margin.Auto,
                LiveChartsCore.Measure.Margin.Auto,
                12,
                24);
            ColoraSuggerimenti(grafico);
        }

        /// <summary>Una fetta per ogni deposito indicato (la cui somma deve essere positiva).</summary>
        /// <param name="depositi">Nome e valore dei depositi da mostrare; le percentuali sono sul loro totale.</param>
        /// <param name="indiciColore">Indice di colore di ogni deposito, da <see cref="Storico.IndiciColore"/>.</param>
        public static void Radiale(PieChart grafico, IReadOnlyList<KeyValuePair<string, int>> depositi, bool mostraEtichette, IReadOnlyDictionary<string, int> indiciColore)
        {
            long sumTotale = depositi.Sum(kv => (long)kv.Value);
            // Il grafico vuole un solo nome di font: il primo della famiglia con grazie.
            string fontSerif = ((FontFamily)Application.Current.Resources["SerifFontFamily"]).Source.Split(',')[0].Trim();

            grafico.Series = depositi.Select(kv => (ISeries)new PieSeries<int>
            {
                Name = kv.Key,
                Values = new[] { kv.Value },
                Fill = new SolidColorPaint(Tema.ColoreGraficoPerDeposito(indiciColore[kv.Key])),
                Pushout = 5,
                HoverPushout = 15,
                ShowDataLabels = mostraEtichette,
                DataLabelsFormatter = _ => mostraEtichette ? kv.Key : string.Empty,
                DataLabelsPaint = new SolidColorPaint(Tema.EtichetteGrafico)
                {
                    SKTypeface = SKTypeface.FromFamilyName(fontSerif, SKFontStyle.Bold)
                },
                DataLabelsPosition = LiveChartsCore.Measure.PolarLabelsPosition.Middle,
                DataLabelsSize = 22,
                ToolTipLabelFormatter = point => $"{Formati.Importo(point.Coordinate.PrimaryValue)} ({Formati.Percentuale(point.Coordinate.PrimaryValue / sumTotale)})"
            }).ToArray();
            ColoraSuggerimenti(grafico);
        }

        /// <summary>Colore delle etichette degli assi, dal tema.</summary>
        private static SolidColorPaint EtichetteAssi() => new(Tema.EtichetteAssi);

        /// <summary>Colori del riquadro che compare passando sopra un punto, dal tema.</summary>
        private static void ColoraSuggerimenti(CartesianChart grafico)
        {
            grafico.TooltipBackgroundPaint = new SolidColorPaint(Tema.SfondoSuggerimento);
            grafico.TooltipTextPaint = new SolidColorPaint(Tema.TestoSuggerimento);
        }

        private static void ColoraSuggerimenti(PieChart grafico)
        {
            grafico.TooltipBackgroundPaint = new SolidColorPaint(Tema.SfondoSuggerimento);
            grafico.TooltipTextPaint = new SolidColorPaint(Tema.TestoSuggerimento);
        }

        /// <summary>Posizione di una data sull'asse orizzontale.</summary>
        private static double InAscissa(DateOnly data) => data.ToDateTime(TimeOnly.MinValue).ToOADate();

        /// <summary>Data corrispondente a una posizione sull'asse orizzontale.</summary>
        private static DateOnly DaAscissa(double ascissa) => DateOnly.FromDateTime(DateTime.FromOADate(ascissa));

        private sealed record ValoreDeposito(string Nome, int Valore);
    }
}
