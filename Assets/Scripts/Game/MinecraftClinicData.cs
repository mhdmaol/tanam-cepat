using System;
using System.Collections.Generic;

namespace TanamCepat.Game
{
    public enum ClinicVisualPreset
    {
        CornDrought = 0,
        ChiliPests = 1,
        TomatoNutrient = 2,
        CarrotShade = 3,
        MelonWaterlogged = 4,
        GrandFinale = 5
    }

    [Serializable]
    public class ClinicChoice
    {
        public string iconResource;
        public string label;
        public bool isCorrect;
        public string wrongFeedback;
    }

    [Serializable]
    public class ClinicCase
    {
        public int caseNumber;
        public string plantTitle;
        public string symptomTag;
        public string villagerName;
        public string villagerDialogue;
        public string factTitle;
        public string factBody;
        public string takeawaySummary;
        public ClinicVisualPreset visualPreset;
        public List<ClinicChoice> choices = new List<ClinicChoice>();
    }

    public static class MinecraftClinicData
    {
        public static List<ClinicCase> BuildCases()
        {
            return new List<ClinicCase>
            {
                new ClinicCase
                {
                    caseNumber = 1,
                    plantTitle = "Tanaman Jagung",
                    symptomTag = "Gejala: Tanah Retak & Daun Layu",
                    villagerName = "Pak Tani Villager",
                    villagerDialogue = "\"Tolong Steve! Tanah ladang jagungku pecah-pecah kering dan daunnya mulai terkulai saat siang hari. Apa tindakan terbaik sekarang?\"",
                    factTitle = "✓ Tepat! Ilmu Penyiraman & Mulsa",
                    factBody = "Menyiram di pagi atau sore hari mengurangi penguapan sehingga air meresap optimal ke akar. Menutup tanah dengan mulsa jerami juga menjaga kelembapan ladang lebih lama.",
                    takeawaySummary = "1. Jagung Layu: Siram pagi/sore di area akar & beri mulsa agar air tidak cepat menguap.",
                    visualPreset = ClinicVisualPreset.CornDrought,
                    choices = new List<ClinicChoice>
                    {
                        new ClinicChoice
                        {
                            iconResource = "Minecraft/mc_icon_water_bucket",
                            label = "Siram merata ke area akar pada pagi/sore hari & beri mulsa jerami",
                            isCorrect = true,
                            wrongFeedback = ""
                        },
                        new ClinicChoice
                        {
                            iconResource = "Minecraft/mc_icon_hazard",
                            label = "Guyur air sebanyak-banyaknya tepat jam 12 siang sampai menggenang",
                            isCorrect = false,
                            wrongFeedback = "Menyiram deras tepat tengah hari terik membuat air cepat menguap, memicu kejutan suhu pada akar, dan genangan justru memicu busuk akar."
                        },
                        new ClinicChoice
                        {
                            iconResource = "Minecraft/mc_icon_shears",
                            label = "Pangkas habis seluruh daunnya supaya tanaman tidak kehausan",
                            isCorrect = false,
                            wrongFeedback = "Memangkas habis semua daun menghilangkan organ fotosintesis pembuat makanan, sehingga jagung justru makin lemah dan gagal tumbuh."
                        }
                    }
                },
                new ClinicCase
                {
                    caseNumber = 2,
                    plantTitle = "Tanaman Cabai",
                    symptomTag = "Gejala: Daun Berlubang & Hama Slime",
                    villagerName = "Pak Tani Villager",
                    villagerDialogue = "\"Waduh! Daun cabai di kebunku banyak yang berlubang digerogoti hama hijau kecil. Bagaimana cara mengatasinya dengan aman?\"",
                    factTitle = "✓ Tepat! Pestisida Nabati Organik",
                    factBody = "Memangkas daun yang rusak parah memutus sumber penyebaran, sementara semprotan pestisida nabati (ekstrak bawang putih atau daun mimba) di sore hari efektif mengusir hama tanpa meracuni tanah.",
                    takeawaySummary = "2. Hama Cabai: Pangkas daun rusak & semprot pestisida nabati bawang putih/mimba sore hari.",
                    visualPreset = ClinicVisualPreset.ChiliPests,
                    choices = new List<ClinicChoice>
                    {
                        new ClinicChoice
                        {
                            iconResource = "Minecraft/mc_icon_water_bucket",
                            label = "Biarkan hamanya dan cukup tambahkan air dua kali lipat",
                            isCorrect = false,
                            wrongFeedback = "Air berlebih tidak mengusir ulat atau hama pemakan daun, malah membuat kondisi terlalu lembap dan mengundang penyakit jamur."
                        },
                        new ClinicChoice
                        {
                            iconResource = "Minecraft/mc_icon_potion_herbal",
                            label = "Pangkas daun rusak parah & semprot pestisida nabati (bawang putih/mimba) sore hari",
                            isCorrect = true,
                            wrongFeedback = ""
                        },
                        new ClinicChoice
                        {
                            iconResource = "Minecraft/mc_icon_hazard",
                            label = "Bakar daun yang berlubang langsung di batangnya agar hama mati",
                            isCorrect = false,
                            wrongFeedback = "Menyalakan api di dekat batang akan merusak jaringan kambium pembuluh angkut air dan seketika mematikan tanaman cabai."
                        }
                    }
                },
                new ClinicCase
                {
                    caseNumber = 3,
                    plantTitle = "Tanaman Tomat",
                    symptomTag = "Gejala: Tumbuh Kerdil & Daun Menguning",
                    villagerName = "Pak Tani Villager",
                    villagerDialogue = "\"Tanah di bedeng tomatku tampak pucat tandus, pertumbuhannya melambat, dan daun bagian bawahnya menguning. Apa yang dibutuhkan?\"",
                    factTitle = "✓ Tepat! Nutrisi Kompos Organik",
                    factBody = "Daun tua yang menguning dan pertumbuhan kerdil menandakan kekurangan Nitrogen serta bahan organik. Menggemburkan tanah lalu memberi kompos matang memulihkan nutrisi tanpa membakar akar.",
                    takeawaySummary = "3. Tomat Menguning: Gemburkan tepi media & beri kompos organik untuk pulihkan unsur hara.",
                    visualPreset = ClinicVisualPreset.TomatoNutrient,
                    choices = new List<ClinicChoice>
                    {
                        new ClinicChoice
                        {
                            iconResource = "Minecraft/mc_icon_compost",
                            label = "Gemburkan tepi media tanam & berikan pupuk kompos organik matang secukupnya",
                            isCorrect = true,
                            wrongFeedback = ""
                        },
                        new ClinicChoice
                        {
                            iconResource = "Minecraft/mc_icon_poison",
                            label = "Tuang pupuk kimia pekat dosis tinggi menempel langsung di batang",
                            isCorrect = false,
                            wrongFeedback = "Pupuk kimia dosis tinggi yang menempel langsung di pangkal batang menyebabkan efek 'root burn' (plasmolisis) yang mengeringkan dan membakar akar."
                        },
                        new ClinicChoice
                        {
                            iconResource = "Minecraft/mc_icon_barrier",
                            label = "Timbun pangkal tanaman dengan pasir kering dan kerikil saja",
                            isCorrect = false,
                            wrongFeedback = "Pasir kering dan kerikil tidak memiliki cadangan unsur hara Nitrogen maupun mikroba penyubur, sehingga daun tomat tetap kekuningan."
                        }
                    }
                },
                new ClinicCase
                {
                    caseNumber = 4,
                    plantTitle = "Tunas Wortel",
                    symptomTag = "Gejala: Batang Pucat Tinggi & Mudah Roboh",
                    villagerName = "Pak Tani Villager",
                    villagerDialogue = "\"Lihat tunas wortel di bawah atap kayu itu! Batangnya memanjang pucat kekuningan dan cepat roboh karena tertutup bayangan.\"",
                    factTitle = "✓ Tepat! Mencegah Etiolasi Tanaman",
                    factBody = "Pertumbuhan batang memanjang pucat dan rapuh disebut etiolasi—terjadi karena bibit mencari cahaya. Sinar matahari pagi minimal 6 jam mengaktifkan klorofil dan memperkuat struktur batang.",
                    takeawaySummary = "4. Tunas Pucat (Etiolasi): Pastikan cahaya matahari pagi minimal 6 jam agar klorofil & batang kuat.",
                    visualPreset = ClinicVisualPreset.CarrotShade,
                    choices = new List<ClinicChoice>
                    {
                        new ClinicChoice
                        {
                            iconResource = "Minecraft/mc_icon_barrier",
                            label = "Tutup rapat petak dengan papan kayu supaya terhindar dari angin",
                            isCorrect = false,
                            wrongFeedback = "Menutup rapat bedengan justru memblokir sinar matahari sepenuhnya, memperparah etiolasi hingga bibit kehabisan cadangan makanan."
                        },
                        new ClinicChoice
                        {
                            iconResource = "Minecraft/mc_icon_water_bucket",
                            label = "Genangi petak dengan air tinggi supaya batangnya ditopang air",
                            isCorrect = false,
                            wrongFeedback = "Menggenangi air tidak menggantikan energi cahaya matahari untuk fotosintesis, malah membuat tunas dan calon umbi wortel cepat membusuk."
                        },
                        new ClinicChoice
                        {
                            iconResource = "Minecraft/mc_icon_sunlight",
                            label = "Buka penghalang atap agar tanaman mendapat sinar matahari pagi minimal 6 jam",
                            isCorrect = true,
                            wrongFeedback = ""
                        }
                    }
                },
                new ClinicCase
                {
                    caseNumber = 5,
                    plantTitle = "Tanaman Semangka",
                    symptomTag = "Gejala: Daun Layu di Tanah Becek Tergenang",
                    villagerName = "Pak Tani Villager",
                    villagerDialogue = "\"Aneh sekali Steve! Tanah kebun semangka ini tergenang air becek, tapi daunnya justru ikut layu terkulai. Kenapa bisa begitu ya?\"",
                    factTitle = "✓ Tepat! Drainase & Oksigen Akar",
                    factBody = "Tanaman bisa layu meski tanah tergenang karena akar terendam tidak mendapat oksigen untuk bernapas dan membusuk, sehingga gagal menyerap air. Membuat parit drainase memulihkan aerasi akar.",
                    takeawaySummary = "5. Layu di Tanah Becek: Buat parit drainase & hentikan siram sementara agar akar bernapas.",
                    visualPreset = ClinicVisualPreset.MelonWaterlogged,
                    choices = new List<ClinicChoice>
                    {
                        new ClinicChoice
                        {
                            iconResource = "Minecraft/mc_icon_water_bucket",
                            label = "Karena daunnya layu, langsung siram tambahan dua ember air",
                            isCorrect = false,
                            wrongFeedback = "Kelayuan pada tanah becek disebabkan akar kekurangan oksigen (hipoksia), bukan kekurangan air! Menambah air hanya mempercepat busuk akar."
                        },
                        new ClinicChoice
                        {
                            iconResource = "Minecraft/mc_icon_hoe",
                            label = "Buat parit drainase agar genangan surut & hentikan penyiraman sementara",
                            isCorrect = true,
                            wrongFeedback = ""
                        },
                        new ClinicChoice
                        {
                            iconResource = "Minecraft/mc_icon_barrier",
                            label = "Injak dan padatkan lumpur di sekitar batang supaya air turun",
                            isCorrect = false,
                            wrongFeedback = "Memadatkan tanah basah merusak pori-pori udara tanah, menahan genangan lebih lama, dan makin mencekik akar semangka."
                        }
                    }
                }
            };
        }
    }
}
