namespace Liganta.Core.DisSistemler.EReceteUretimi;

public static class EReceteBolumleri
{
    private static readonly string[] GundeBir = ["1x1"];
    private static readonly string[] GundeIki = ["2x1"];
    private static readonly string[] GundeBirIki = ["1x1", "2x1"];
    private static readonly string[] Agri = ["2x1", "3x1"];
    private static readonly string[] Inhaler = ["2x2", "3x2", "4x2"];
    private static readonly string[] Sprey = ["1x2", "2x2"];
    private static readonly string[] Gabapentin = ["3x1", "3x2", "3x3", "3x4", "3x5"];

    private static IlacGrubu G(string atc, string tani, string taniAdi, bool raporlu, string[] dozlar, HastaCinsiyeti? cinsiyet = null) => new(atc, tani, taniAdi, raporlu, dozlar, cinsiyet);

    public static IReadOnlyList<ReceteBolumu> Tumu { get; } =
    [
        new("Kardiyoloji", ["Dr. Kemal Aydın", "Dr. Leyla Tunç"],
        [
            G("C09AA", "I10", "Esansiyel hipertansiyon", true, GundeBir),
            G("C09CA", "I10", "Esansiyel hipertansiyon", true, GundeBir),
            G("C08CA", "I10", "Esansiyel hipertansiyon", true, GundeBir),
            G("C07AB", "I10", "Esansiyel hipertansiyon", true, GundeBir),
            G("C10AA", "I25.1", "Koroner arter hastalığı", true, GundeBir),
            G("C10AX", "E78.0", "Saf hiperkolesterolemi", true, GundeBir),
            G("B01AC", "I25.1", "Koroner arter hastalığı", true, GundeBir),
            G("B01AA", "I48", "Atriyal fibrilasyon", true, GundeBir)
        ]),
        new("İç hastalıkları", ["Dr. Selim Ateş", "Dr. Ayşe Korkmaz"],
        [
            G("A10BA", "E11", "Tip 2 diyabet", true, GundeBirIki),
            G("A10BB", "E11", "Tip 2 diyabet", true, GundeBir),
            G("C10AA", "E78.0", "Saf hiperkolesterolemi", true, GundeBir),
            G("C09AA", "I10", "Esansiyel hipertansiyon", true, GundeBir),
            G("B01AC", "I25.1", "Koroner arter hastalığı", true, GundeBir),
            G("A02BC", "K21.9", "Gastroözofageal reflü hastalığı", false, GundeBir),
            G("N02BE", "R50.9", "Ateş", false, Agri)
        ]),
        new("Endokrinoloji", ["Dr. Derya Koç", "Dr. Murat Eren"],
        [
            G("H03AA", "E03.9", "Hipotiroidi", true, GundeBir),
            G("A10BA", "E11", "Tip 2 diyabet", true, GundeBirIki),
            G("A10BB", "E11", "Tip 2 diyabet", true, GundeBir),
            G("C10AA", "E78.0", "Saf hiperkolesterolemi", true, GundeBir)
        ]),
        new("Kulak burun boğaz", ["Dr. Nur Güler", "Dr. Tolga Bilgin"],
        [
            G("J01CR", "J01.9", "Akut sinüzit", false, GundeIki),
            G("J01CA", "J03.9", "Akut tonsillit", false, GundeIki),
            G("J01DC", "J01.9", "Akut sinüzit", false, GundeIki),
            G("J01FA", "J02.9", "Akut farenjit", false, GundeBir),
            G("R06AX", "J30.4", "Alerjik rinit", false, GundeBir),
            G("R06AE", "J30.4", "Alerjik rinit", false, GundeBir),
            G("R01AD", "J30.4", "Alerjik rinit", false, Sprey),
            G("N02BE", "J03.9", "Akut tonsillit", false, Agri)
        ]),
        new("Göğüs hastalıkları", ["Dr. Serkan Oral", "Dr. Melek Arı"],
        [
            G("R03AC", "J45.9", "Astım", false, Inhaler),
            G("R03DC", "J45.9", "Astım", true, GundeBir),
            G("J01FA", "J20.9", "Akut bronşit", false, GundeBir),
            G("J01MA", "J18.9", "Pnömoni", false, GundeIki),
            G("R06AX", "J30.4", "Alerjik rinit", false, GundeBir)
        ]),
        new("Aile hekimliği", ["Dr. Burak Şen", "Dr. Gül Demirtaş"],
        [
            G("N02BE", "R51", "Baş ağrısı", false, Agri),
            G("M01AE", "M79.1", "Miyalji", false, GundeIki),
            G("J01CA", "J03.9", "Akut tonsillit", false, GundeIki),
            G("R06AE", "J30.4", "Alerjik rinit", false, GundeBir),
            G("A02BC", "K21.9", "Gastroözofageal reflü hastalığı", false, GundeBir),
            G("C09AA", "I10", "Esansiyel hipertansiyon", true, GundeBir),
            G("A10BA", "E11", "Tip 2 diyabet", true, GundeBirIki)
        ]),
        new("Ortopedi ve travmatoloji", ["Dr. Cem Yavuz", "Dr. Sibel Ak"],
        [
            G("M01AE", "M54.5", "Bel ağrısı", false, GundeIki),
            G("M01AB", "M54.5", "Bel ağrısı", false, GundeIki),
            G("N02BE", "M25.5", "Eklem ağrısı", false, Agri),
            G("B01AB", "Z96.6", "Ortopedik eklem protezi", true, GundeBir),
            G("A02BC", "K29.7", "Gastrit", false, GundeBir)
        ]),
        new("Nöroloji", ["Dr. Hakan Uçar", "Dr. Ebru Polat"],
        [
            G("N03AX", "G62.9", "Polinöropati", true, Gabapentin),
            G("N03AE", "G40.9", "Epilepsi", true, GundeBirIki),
            G("N02BE", "G43.9", "Migren", false, Agri),
            G("M01AE", "G43.9", "Migren", false, GundeIki)
        ]),
        new("Psikiyatri", ["Dr. Can Yalın", "Dr. Selin Aksoy"],
        [
            G("N06AB", "F32.9", "Depresif bozukluk", true, GundeBir),
            G("N05BA", "F41.1", "Yaygın anksiyete bozukluğu", false, GundeBirIki),
            G("N06BA", "F90.0", "Dikkat eksikliği ve hiperaktivite bozukluğu", true, GundeBirIki),
            G("N03AE", "F41.0", "Panik bozukluk", false, GundeBir)
        ]),
        new("Üroloji", ["Dr. Okan Yurt", "Dr. Deniz Kara"],
        [
            G("G04CB", "N40", "Benign prostat hiperplazisi", true, GundeBir, HastaCinsiyeti.Erkek),
            G("J01MA", "N39.0", "İdrar yolu enfeksiyonu", false, GundeIki),
            G("J01CR", "N39.0", "İdrar yolu enfeksiyonu", false, GundeIki),
            G("M01AE", "N20.0", "Böbrek taşı", false, GundeIki)
        ]),
        new("Gastroenteroloji", ["Dr. Volkan Er", "Dr. Pınar Sezer"],
        [
            G("A02BC", "K25.9", "Mide ülseri", false, GundeBirIki),
            G("J01FA", "B98.0", "Helicobacter pylori enfeksiyonu", false, GundeIki),
            G("J01CA", "B98.0", "Helicobacter pylori enfeksiyonu", false, GundeIki)
        ]),
        new("Algoloji", ["Dr. Tuncay Işık", "Dr. Esra Bal"],
        [
            G("N02AA", "G89.3", "Kanserle ilişkili ağrı", true, GundeIki),
            G("N02AB", "G89.3", "Kanserle ilişkili ağrı", true, GundeBir),
            G("N03AX", "G89.2", "Kronik ağrı", true, Gabapentin),
            G("N02BE", "G89.2", "Kronik ağrı", false, Agri)
        ]),
        new("Enfeksiyon hastalıkları", ["Dr. Zafer Kılıç", "Dr. Aslı Toprak"],
        [
            G("J01MA", "N39.0", "İdrar yolu enfeksiyonu", false, GundeIki),
            G("J01DC", "J18.9", "Pnömoni", false, GundeIki),
            G("J01FA", "J18.9", "Pnömoni", false, GundeBir),
            G("J01CR", "L03.9", "Selülit", false, GundeIki)
        ]),
        new("Çocuk sağlığı ve hastalıkları", ["Dr. Elif Acar", "Dr. Onur Saygın"],
        [
            G("J01CR", "J01.9", "Akut sinüzit", false, GundeIki),
            G("J01CA", "H66.9", "Orta kulak iltihabı", false, GundeIki),
            G("R06AE", "J30.4", "Alerjik rinit", false, GundeBir),
            G("R03DC", "J45.9", "Astım", true, GundeBir),
            G("N02BE", "R50.9", "Ateş", false, Agri)
        ], CocukBolumu: true)
    ];
}
