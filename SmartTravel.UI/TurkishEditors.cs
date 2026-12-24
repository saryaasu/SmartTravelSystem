using DevExpress.XtraEditors.Controls;

namespace SmartTravel.UI;

/// <summary>DevExpress düğmelerinin Türkçe karşılıkları.</summary>
sealed class TurkishEditors : Localizer
{
    public override string GetLocalizedString(StringId id) => id switch
    {
        StringId.OK or StringId.XtraMessageBoxOkButtonText => "Tamam",
        StringId.Cancel or StringId.XtraMessageBoxCancelButtonText => "Vazgeç",
        StringId.XtraMessageBoxYesButtonText => "Evet",
        StringId.XtraMessageBoxNoButtonText => "Hayır",
        StringId.DateEditToday => "Bugün",
        StringId.DateEditClear => "Temizle",
        _ => base.GetLocalizedString(id)
    };
}
