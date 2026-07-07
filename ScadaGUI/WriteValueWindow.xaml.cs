using DataConcentrator;
using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;

namespace ScadaGUI
{
    /// <summary>
    /// Interaction logic for WriteValueWindow.xaml
    /// </summary>
    // Mali prozor za upis vrednosti u izlazni tag (AnalogOutput ili DigitalOutput) -
    // otvara se preko "Write" dugmeta u glavnom prozoru.
    public partial class WriteValueWindow : Window
    {
        private readonly Tag tag;

        // digitalni izlaz ima samo 0/1 pa mu treba drugaciji unos (combo box umesto textbox-a)
        private readonly bool isDigital;

        // vrednost koju je korisnik uneo - cita je MainWindowViewModel radi logovanja
        public double EnteredValue { get; private set; }

        public WriteValueWindow(Tag tag)
        {
            InitializeComponent();

            this.tag = tag;
            isDigital = tag is DigitalOutput;

            titleText.Text = $"Write value to {tag.Name}";

            if (tag is AnalogOutput ao)
            {
                // prikazujemo dozvoljeni opseg i trenutnu vrednost kao pomoc korisniku
                hintText.Text = $"Allowed range: {ao.LowLimit} - {ao.HighLimit} {ao.Units}";
                valueBox.Text = ao.CurrentValue.ToString(CultureInfo.InvariantCulture);
            }
            else if (isDigital)
            {
                hintText.Text = "Digital output: 0 (Off) or 1 (On)";
                valueBox.Visibility = Visibility.Collapsed;
                valueCombo.Visibility = Visibility.Visible;
            }
        }

        // Klik na "Write" - cita vrednost (u zavisnosti od tipa taga), pokusava da je upise
        // preko WriteValue() metode (koja i sama validira opseg), i prikazuje gresku ako ne uspe
        private void WriteBtn_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                double value;

                if (isDigital)
                {
                    value = ((ComboBoxItem)valueCombo.SelectedItem).Content.ToString().StartsWith("1") ? 1 : 0;
                }
                else
                {
                    if (!double.TryParse(valueBox.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out value))
                    {
                        throw new ValidationException("Vrednost mora biti broj.");
                    }
                }

                if (tag is AnalogOutput ao)
                {
                    ao.WriteValue(value);
                }
                else if (tag is DigitalOutput doutput)
                {
                    doutput.WriteValue(value);
                }

                EnteredValue = value;
                DialogResult = true;
                Close();
            }
            catch (ValidationException ex)
            {
                errorText.Text = ex.Message;
                errorText.Visibility = Visibility.Visible;
            }
            catch (ArgumentOutOfRangeException ex)
            {
                // ovo baca WriteValue() kad je vrednost van dozvoljenog opsega (LowLimit/HighLimit ili ne 0/1)
                errorText.Text = ex.Message;
                errorText.Visibility = Visibility.Visible;
                Logger.LogError($"Upis vrednosti u tag '{tag.Name}'", ex);
            }
        }

        private void CancelBtn_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}
