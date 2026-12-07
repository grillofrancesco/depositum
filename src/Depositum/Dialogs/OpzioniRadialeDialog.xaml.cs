using Microsoft.UI.Xaml.Controls;
using System;
using System.Collections.Generic;

namespace Depositum.Dialogs
{
    /// <summary>
    /// Opzioni del grafico radiale: nomi dei depositi sulle fette e depositi da mostrare.
    /// Ogni scelta ha effetto subito: il dialogo aggiorna <see cref="MostraEtichette"/> e l'insieme
    /// dei depositi visibili ricevuto dal chiamante, poi solleva <see cref="OpzioniCambiate"/>.
    /// </summary>
    public sealed partial class OpzioniRadialeDialog : ContentDialog
    {
        /// <param name="mostraEtichette">Se i nomi sono attualmente mostrati sulle fette.</param>
        /// <param name="nomiDepositi">Tutti i depositi tra cui scegliere.</param>
        /// <param name="depositiVisibili">Depositi attualmente mostrati; il dialogo lo modifica direttamente.</param>
        public OpzioniRadialeDialog(bool mostraEtichette, IEnumerable<string> nomiDepositi, ISet<string> depositiVisibili)
        {
            InitializeComponent();

            ChkEtichette.IsChecked = mostraEtichette;
            ChkEtichette.Checked += (_, _) => OpzioniCambiate?.Invoke(this, EventArgs.Empty);
            ChkEtichette.Unchecked += (_, _) => OpzioniCambiate?.Invoke(this, EventArgs.Empty);

            CaselleDepositi.Aggiungi(Pannello, nomiDepositi, depositiVisibili, () => OpzioniCambiate?.Invoke(this, EventArgs.Empty));
        }

        /// <summary>Se mostrare i nomi dei depositi sulle fette.</summary>
        public bool MostraEtichette => ChkEtichette.IsChecked == true;

        /// <summary>Sollevato a ogni modifica delle etichette o dei depositi visibili.</summary>
        public event EventHandler? OpzioniCambiate;
    }
}
