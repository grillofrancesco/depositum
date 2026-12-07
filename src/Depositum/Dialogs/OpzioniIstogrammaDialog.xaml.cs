using Microsoft.UI.Xaml.Controls;
using System;
using System.Collections.Generic;

namespace Depositum.Dialogs
{
    /// <summary>
    /// Opzioni dell'istogramma: depositi da mostrare.
    /// Ogni scelta ha effetto subito: il dialogo aggiorna l'insieme dei depositi visibili
    /// ricevuto dal chiamante, poi solleva <see cref="OpzioniCambiate"/>.
    /// </summary>
    public sealed partial class OpzioniIstogrammaDialog : ContentDialog
    {
        /// <param name="nomiDepositi">Tutti i depositi tra cui scegliere.</param>
        /// <param name="depositiVisibili">Depositi attualmente mostrati; il dialogo lo modifica direttamente.</param>
        public OpzioniIstogrammaDialog(IEnumerable<string> nomiDepositi, ISet<string> depositiVisibili)
        {
            InitializeComponent();
            CaselleDepositi.Aggiungi(Pannello, nomiDepositi, depositiVisibili, () => OpzioniCambiate?.Invoke(this, EventArgs.Empty));
        }

        /// <summary>Sollevato a ogni modifica dei depositi visibili.</summary>
        public event EventHandler? OpzioniCambiate;
    }
}
