namespace Udyat.Core.Usage;

/// <summary>Cuánto se puede fiar el usuario de una cifra. Se enseña siempre junto a ella.</summary>
public enum DataQuality
{
    /// <summary>La IA no da el dato. Se dice, no se inventa.</summary>
    Unknown,

    /// <summary>Se leyó hace demasiado o el límite ya se ha reiniciado desde entonces.</summary>
    Old,

    /// <summary>Lo calcula Udyat a partir de otros datos.</summary>
    Estimated,

    /// <summary>Lo da la propia IA.</summary>
    Official,
}
