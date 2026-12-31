namespace Zakarni.UI;

/// <summary>Short remembrances and duas the floating widget opens up to show.</summary>
public sealed record Thikr(string Text, string Meaning)
{
    private static readonly Thikr Blessing = new("اللَّهُمَّ صَلِّ وَسَلِّمْ عَلَى نَبِيِّنَا مُحَمَّدٍ ﷺ", "O Allah, send blessings and peace upon our Prophet Muhammad ﷺ");

    private static readonly Thikr[] Others =
    {
        new("سُبْحَانَ اللَّهِ وَبِحَمْدِهِ، سُبْحَانَ اللَّهِ الْعَظِيمِ", "Glory and praise be to Allah, glory be to Allah the Almighty"),
        new("رَبَّنَا آتِنَا فِي الدُّنْيَا حَسَنَةً وَفِي الْآخِرَةِ حَسَنَةً وَقِنَا عَذَابَ النَّارِ", "Our Lord, grant us good in this world and good in the Hereafter, and protect us from the torment of the Fire"),
        new("أَسْتَغْفِرُ اللَّهَ وَأَتُوبُ إِلَيْهِ", "I seek Allah's forgiveness and turn to Him in repentance"),
        new("اللَّهُمَّ أَعِنِّي عَلَى ذِكْرِكَ وَشُكْرِكَ وَحُسْنِ عِبَادَتِكَ", "O Allah, help me to remember You, thank You and worship You well"),
        new("لَا حَوْلَ وَلَا قُوَّةَ إِلَّا بِاللَّهِ", "There is no power and no strength except through Allah"),
        new("رَبِّ اشْرَحْ لِي صَدْرِي وَيَسِّرْ لِي أَمْرِي", "My Lord, uplift my heart and make my task easy"),
        new("سُبْحَانَ اللَّهِ، وَالْحَمْدُ لِلَّهِ، وَلَا إِلَهَ إِلَّا اللَّهُ، وَاللَّهُ أَكْبَرُ", "Glory be to Allah, praise be to Allah, there is no god but Allah, and Allah is the Greatest"),
        new("اللَّهُمَّ إِنِّي أَسْأَلُكَ الْهُدَى وَالتُّقَى وَالْعَفَافَ وَالْغِنَى", "O Allah, I ask You for guidance, piety, modesty and contentment"),
        new("لَا إِلَهَ إِلَّا أَنْتَ سُبْحَانَكَ إِنِّي كُنْتُ مِنَ الظَّالِمِينَ", "There is no god but You. Glory be to You, I have certainly done wrong"),
        new("يَا مُقَلِّبَ الْقُلُوبِ ثَبِّتْ قَلْبِي عَلَى دِينِكَ", "O Turner of hearts, keep my heart firm upon Your religion"),
        new("رَبِّ زِدْنِي عِلْمًا", "My Lord, increase me in knowledge"),
        new("لَا إِلَهَ إِلَّا اللَّهُ وَحْدَهُ لَا شَرِيكَ لَهُ، لَهُ الْمُلْكُ وَلَهُ الْحَمْدُ، وَهُوَ عَلَى كُلِّ شَيْءٍ قَدِيرٌ", "There is no god but Allah alone, without partner. His is the dominion and His is the praise, and He has power over all things"),
        new("حَسْبِيَ اللَّهُ لَا إِلَهَ إِلَّا هُوَ، عَلَيْهِ تَوَكَّلْتُ، وَهُوَ رَبُّ الْعَرْشِ الْعَظِيمِ", "Allah is sufficient for me. There is no god but Him. In Him I put my trust, and He is the Lord of the Mighty Throne"),
        new("رَبَّنَا لَا تُزِغْ قُلُوبَنَا بَعْدَ إِذْ هَدَيْتَنَا وَهَبْ لَنَا مِنْ لَدُنْكَ رَحْمَةً", "Our Lord, do not let our hearts deviate after You have guided us, and grant us Your mercy"),
    };

    private static int _shown;
    private static int _other = Random.Shared.Next(Others.Length); // a new place each start, then in order

    /// <summary>Every other turn is the blessing on the Prophet; the rest go round in order.</summary>
    public static Thikr Next() => _shown++ % 2 == 0 ? Blessing : Others[_other++ % Others.Length];
}
