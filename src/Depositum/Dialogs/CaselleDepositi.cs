using Microsoft.UI.Xaml.Controls;
using System;
using System.Collections.Generic;

namespace Depositum.Dialogs
{
    /// <summary>
    /// Caselle di spunta "depositi visibili", comuni ai dialoghi di opzione di tutti i grafici.
    /// </summary>
    internal static class CaselleDepositi
    {
        /// <summary>
        /// Aggiunge al pannello una casella per ogni deposito. Ogni spunta modifica subito
        /// <paramref name="depositiVisibili"/> e poi richiama <paramref name="cambiato"/>.
        /// </summary>
        public static void Aggiungi(Panel pannello, IEnumerable<string> nomiDepositi, ISet<string> depositiVisibili, Action cambiato)
        {
            foreach (string nome in nomiDepositi)
            {
                var casella = new CheckBox { Content = nome, IsChecked = depositiVisibili.Contains(nome) };
                casella.Checked += (_, _) => { depositiVisibili.Add(nome); cambiato(); };
                casella.Unchecked += (_, _) => { depositiVisibili.Remove(nome); cambiato(); };
                pannello.Children.Add(casella);
            }
        }
    }
}
