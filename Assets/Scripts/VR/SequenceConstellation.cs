using System;

public enum ResultatConstellation
{
    Ignore,
    Correct,
    Erreur,
    Reussite
}

/// <summary>
/// Regles de l'epreuve, independantes de l'interface et du moteur reseau.
/// Une erreur efface la progression. Une reussite reste acquise.
/// </summary>
public sealed class SequenceConstellation
{
    private readonly int[] ordre;
    private readonly int nombreEtoiles;

    public int Progression { get; private set; }
    public bool EstReussie => Progression == ordre.Length;

    public SequenceConstellation(int[] ordreAttendu, int nombreEtoiles)
    {
        if (ordreAttendu == null || ordreAttendu.Length < 2)
            throw new ArgumentException("L'ordre doit contenir au moins deux etoiles.");
        if (nombreEtoiles < 1)
            throw new ArgumentException("Il faut au moins une etoile.");

        ordre = (int[])ordreAttendu.Clone();
        this.nombreEtoiles = nombreEtoiles;
        foreach (int id in ordre)
            if (id < 0 || id >= nombreEtoiles)
                throw new ArgumentException("Un identifiant de l'ordre est hors limites.");
    }

    public ResultatConstellation Choisir(int id)
    {
        if (EstReussie || id < 0 || id >= nombreEtoiles)
            return ResultatConstellation.Ignore;

        if (id != ordre[Progression])
        {
            Progression = 0;
            return ResultatConstellation.Erreur;
        }

        Progression++;
        return EstReussie ? ResultatConstellation.Reussite : ResultatConstellation.Correct;
    }

    public void Effacer()
    {
        if (!EstReussie)
            Progression = 0;
    }

    // Pour le redemarrage d'une partie ou les essais de developpement.
    public void Reinitialiser()
    {
        Progression = 0;
    }
}
