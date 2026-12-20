# Realms on the regional map, 1 May 1035

The map's borders show who held what on about **1 May 1035 (AH 426)**: Harun of Khwarazm is still alive, the Seljuks are camped in Khwarazm, and Nasa, Farava and Dihistan are still Ghaznavid. By September 1035 the Seljuks hold those three districts.

## How the borders are drawn

These states had no surveyed frontiers. `Assets/WarsOfTheNomads/Campaign/UI/Realms1035.cs` lists the towns each realm held. Every town is a **region** with its own city marker, and the map gives every point of land to the region of the nearest listed town. Region edges are therefore midpoints between towns, not recorded boundaries: they ignore mountains, rivers and deserts, and a realm with few listed towns can look larger or smaller than it was. Steppe and desert that no state ruled are left uncoloured.

A thin line separates regions. A heavier line separates countries, drawn on each side in that country's own colour; the colours are chosen to differ from each other. When the Seljuk following wins a region, that region changes owner and the map repaints in the Seljuk colour.

Town names and coordinates are rounded modern positions of the sites, entered from memory and not checked one by one. Names were assigned to the coordinates by hand; where a site is uncertain it is listed below under its realm's confidence. Trade and stock for all but eight long-standing sites are placeholders.

## Realms, rulers and confidence

| Realm on the map | Ruler in 1035 | Towns used | Status | Confidence |
|---|---|---|---|---|
| Ghaznavid sultanate | Mas'ud I | Nishapur, Tus, Sarakhs, Merv, Abivard, Nasa, Farava, Dihistan, Herat, Balkh, Bust, Tirmidh, Rayy, Qazvin, Isfahan (occupied), Sistan, Ghur, Chaghaniyan | Independent; Sistan, Ghur and Chaghaniyan are vassals | High; Tus by inference |
| Khwarazm | Harun b. Altuntash, then Isma'il Khandan from May | Gurganj, Kath, Hazarasp, Khiva | In revolt from the Ghaznavids since 1034 | High |
| Qarakhanids | Yusuf b. 'Ali-Tegin, a minor | Bukhara, Samarkand, Kish, Nasaf | Independent; nothing south of the Oxus | High |
| Ziyarids | Anushirvan in name, Abu Kalijar b. Vayhan in fact | Gurgan, Astarabad, Sari, Amul | Tributary to the Ghaznavids, invaded by Mas'ud in spring 1035 | High |
| Buyids of Iraq | Jalal al-Dawla | Baghdad, Wasit | Independent, weak | High |
| Buyids of Fars | Abu Kalijar | Shiraz, Ahvaz, Basra, Kerman | Independent rival of Iraq | High; Kerman medium |
| Kakuyids | 'Ala' al-Dawla Muhammad | Yazd, Shapur-Khwast, Hamadan, Nihavand | Rebel Ghaznavid tributary, driven from Isfahan | Medium; Hamadan and Nihavand contested |
| Annazids | Abu'l-Shawk Faris | Hulwan, Daquqa, Shahrazur, Bandanijin | Independent | Medium |
| Kurdish lords | A Hasanwayhid remnant | Kermanshah, Dinavar | Petty local lords | Medium; Dinavar not verified |
| Mazyadids | Dubays I | al-Jami'ayn, al-Nil | Buyid client | Medium |
| Uqaylids | Qirwash b. al-Muqallad | Mosul, Nisibis, Sinjar, Anbar; Tikrit under a cadet line | Nominal Buyid vassal | High; Tikrit medium |
| Marwanids | Nasr al-Dawla | Amid, Mayyafariqin, Hisn Kayfa, Jazirat Ibn Umar, Akhlat | Independent | High; the last two low |
| Numayrids | Shabib b. Waththab | Harran, Raqqa, Saruj | Paid tribute to Byzantium | Medium |
| Byzantine Empire | Michael IV | Trebizond, Theodosiopolis, Manzikert, Van, Archesh, Berkri, Melitene, Edessa | Independent | High; Berkri and Edessa medium |
| Armenian kingdoms | Hovhannes-Smbat III at Ani, with Kars, Tashir-Dzoraget and Syunik | Ani, Kars, Lori, Kapan | Shown as one realm; they were four | Medium |
| Georgia | Bagrat IV, a minor | Kutaisi, Kartli | Independent, without Tbilisi or Kakheti | High |
| Tbilisi | Emir Ja'far | Tbilisi | Independent emirate | Medium |
| Kakheti | Kvirike III | Telavi, Hereti | Independent | High |
| Shaddadids | Lashkari II at Ganja; Abu'l-Aswar at Dvin | Ganja, Shamkir, Barda, Dvin | Two lines, shown as one | High for rulers, low for extent |
| Shirvan | Abu Mansur 'Ali | Shamakhi, Baylaqan, Baku | Independent | High; Baku low |
| Derbent | 'Abd al-Malik II | Derbent | Contested with Shirvan until 12 May 1035 | Medium |
| Rawadids | Wahsudan b. Mamlan | Tabriz, Maragha, Ardabil, Khoy, Salmas | Independent, with Oghuz auxiliaries since 1029 | High; Ardabil, Khoy and Salmas low |
| Hadhbani Kurds | Abu'l-Hayja b. Rabib al-Dawla | Urmia, Ushnu | Autonomous | Medium |
| Sallarids | A son of Ibrahim II | Sarjahan, Shamiran | Tributary to the Ghaznavids | Low to medium |

Unruled land on the map: the Turkmen and Oghuz steppe around the Balkhan mountains, the Karakum, the Kipchak steppe north of Transoxiana, the Great Kavir, the Lut and the Syrian desert.

## Region names and what was checked

Every town on the map is a region with a city marker, and the names were matched to coordinates by hand. Only the names below were checked against sources; the rest come from general knowledge of the period and have **not** been checked one by one. A name is no proof the realm held the town on 1 May 1035.

| Name on the map | Finding | Action |
|---|---|---|
| Nasa, Dihistan, Farava | Mas'ud ceded all three to Toghrul, Chaghri and Yabghu in 1035 ([Iranica, Dehestan](https://iranicaonline.org/articles/dehestan)). | Kept; Ghaznavid on 1 May. |
| Bayhaq | The medieval region whose towns were Sabzavar and Khosrowjerd ([Iranica, Bayhaq](https://www.iranicaonline.org/articles/bayhaq)). | Was "Sabzevar"; renamed. |
| Marw al-Rudh | The medieval city near Bala Murghab, in Gharjistan ([Wikipedia, Bala Murghab](https://en.wikipedia.org/wiki/Bala_Murghab)). | Was "Badghis", a district; renamed. |
| Fasa | A town of Fars. Istakhr had been declining since Shiraz became the seat and was abandoned in the 11th century ([Wikipedia, Istakhr](https://en.wikipedia.org/wiki/Istakhr)). | Was "Istakhr"; replaced. Fasa is from general knowledge. |
| Erzincan | Called Keltzene in Greek, a district name ([Wikipedia, Erzincan](https://en.wikipedia.org/wiki/Erzincan)). | Was "Keltzene"; renamed. |
| Samshvilde, Uplistsikhe, Tskhumi | Lori fortress is dated between 1005 and 1065 by different sources, and one says the kingdom's capital moved to it from Samshvilde ([Armeniapedia](https://armeniapedia.org/wiki/Lori_Berd), [Wikipedia](https://www.wikipedia.org/wiki/Lori_Fortress)). Kartli and Abkhazia are regions, not cities. | "Lori", "Kartli" and "Abkhazia" replaced; the new names are from general knowledge, medium confidence. |
| Kapan | Capital of the kingdom of Syunik through the 11th century until 1103 ([Wikipedia](https://en.wikipedia.org/wiki/Kingdom_of_Syunik)). | Kept. |
| Telavi | Capital of Kvirike III ([Wikipedia](https://en.wikipedia.org/wiki/Kvirike_III_of_Kakheti)). | Kept. |
| Gurganj, Kath, Hazarasp, Khiva | Kath, Gurganj and Hazarasp were Khwarazm's main cities; Khiva was a minor place, first recorded in 10th-century accounts. | Kept; Khiva is a small town. |
| Baku | Shamakhi was the Shirvanshah capital until the move to Baku after 1191 ([Wikipedia, Shirvanshahs](https://en.wikipedia.org/wiki/Shirvanshahs)). Baku was a minor port. | Kept as a minor city. |
| Ghur | A highland region; Firuzkuh, its later seat, dates from the 12th century ([Iranica, Firuzkuh](https://www.iranicaonline.org/articles/firuzkuh/)). | Kept as a region marker. |
| Zarand | A sizeable town in the 10th century, per al-Muqaddasi as summarized in [Iranica](https://www.iranicaonline.org/?p=11717). | Kept. |
| Samtskhe, Hereti, Oltisi | Region or fort names. | Kept; not confirmed as cities. |

## Known weaknesses

- **Western Iran is the least certain.** Isfahan changed hands in 1034–36, and Hamadan and Nihavand may already have been lost by the Kakuyids in spring 1035.
- **The Sallarid area is too large.** No holder was found for Zanjan and Abhar in 1035, so the nearest-town rule gives that country to the Sallarids.
- **Left out:** the Bavandids, Khuttal, Makran and Qusdar, the Hazaraspid and Shabankara Kurds, and the Oghuz Yabghu at Jand, which lies north of the map.
- **Dates disagree.** Sources differ by up to a year on 'Ali-Tegin's death, Harun's murder, the loss of Rayy and the expulsion from Kerman.
- **Not verified for 1035:** Kufa, Dinavar, Khoy, Erbil, and the limits of Kipchak and Oghuz grazing.

## Sources read

- C. E. Bosworth, "The early Ghaznavids", Cambridge History of Iran IV (1975): [text](https://archive.org/stream/bosworth-1975-early-ghaznavids/Bosworth_1975_Early_Ghaznavids_djvu.txt).
- C. E. Bosworth, "The political and dynastic history of the Iranian world", Cambridge History of Iran V (1968): [text](https://archive.org/stream/Bosworth1968Iran10001217/Bosworth_1968_Iran_1000-1217_djvu.txt).
- Ö. S. Hunkan, *bilig* 40 (2007), citing Bayhaqi: [PDF](https://bilig.yesevi.edu.tr/files/articles/657/blg-07-002860-yayin-dosyasi.pdf).
- Encyclopaedia Iranica: [Ziyarids](https://www.iranicaonline.org/articles/ziyarids), [Buyids](https://www.iranicaonline.org/articles/buyids), [Rawwadids](https://www.iranicaonline.org/articles/rawwadids), [Azerbaijan iv](https://www.iranicaonline.org/articles/azerbaijan-iv), [Ghurids](https://www.iranicaonline.org/articles/ghurids), [Jand](https://www.iranicaonline.org/articles/jand), and the articles on Abu Sahl Hamdowi, 'Ala' al-Dawla Muhammad, the Annazids and Altuntash.
- Wikipedia articles for the Jazira, Iraq and the Caucasus, including [Jalal al-Dawla](https://en.wikipedia.org/wiki/Jalal_al-Dawla), [Abu Kalijar](https://en.wikipedia.org/wiki/Abu_Kalijar), [Qirwash ibn al-Muqallad](https://en.wikipedia.org/wiki/Qirwash_ibn_al-Muqallad), [Numayrid dynasty](https://en.wikipedia.org/wiki/Numayrid_dynasty), [Rawadid dynasty](https://en.wikipedia.org/wiki/Rawadid_dynasty), [Sallarid dynasty](https://en.wikipedia.org/wiki/Sallarid_dynasty), [Shaddadids](https://en.wikipedia.org/wiki/Shaddadids), [Bagrat IV of Georgia](https://en.wikipedia.org/wiki/Bagrat_IV_of_Georgia) and [Vaspurakan](https://en.wikipedia.org/wiki/Vaspurakan). The Jazira and Caucasus rows rest mainly on these.
