using ClaimLens.Domain.Enums;

namespace ClaimLens.DataGenerator;

internal enum Scenario { RearEnd, LaneChange, PotholeSkid, StrayAnimal, ParkedHitAndRun, TwoWheelerCutIn, Pedestrian, WrongSide }

internal enum Language { English, Hinglish, Hindi }

/// <summary>The same sentence in English, romanised Hindi (Hinglish) and Devanagari Hindi.</summary>
internal sealed record Trilingual(string En, string Hinglish, string Hindi)
{
    public string In(Language language) => language switch
    {
        Language.Hinglish => Hinglish,
        Language.Hindi => Hindi,
        _ => En,
    };
}

internal sealed record ScenarioText(
    Scenario Scenario,
    float Weight,
    bool HasThirdPartyVehicle,
    VehicleType? ThirdPartyVehicleType,  // null = any type
    bool HasPedestrian,
    bool ThirdPartyInjured,
    float SeverityFactor,                // scales the claimed amount
    string[] Descriptions,               // placeholders: {area} {city} {insured} {other}
    Trilingual InsuredStatement,
    Trilingual? ThirdPartyStatement,     // the other driver, or the pedestrian
    Trilingual WitnessStatement,
    string[] CarDamage,
    string[] TwoWheelerDamage);

internal static class TextBank
{
    public static readonly ScenarioText[] Scenarios =
    [
        new(Scenario.RearEnd, 20, true, null, false, false, 1.0f,
            ["Insured {insured} was waiting at the traffic signal near {area}, {city} when a {other} hit it from behind.",
             "Slow-moving traffic on the {area} stretch in {city}; the {other} behind failed to stop in time and rear-ended the insured {insured}."],
            new("I had stopped at the red light. The vehicle behind me did not brake and hit me from the back.",
                "Main red light pe ruka hua tha, peeche wali gaadi ne brake nahi lagaya aur seedha thok diya.",
                "मैं लाल बत्ती पर रुका हुआ था, पीछे वाली गाड़ी ने ब्रेक नहीं लगाया और सीधे टक्कर मार दी।"),
            new("The vehicle in front stopped suddenly. I braked but the road was wet.",
                "Aage wali gaadi ne achanak brake maara, road geela tha toh meri gaadi ruk nahi payi.",
                "आगे वाली गाड़ी ने अचानक ब्रेक मारा, सड़क गीली थी इसलिए मेरी गाड़ी नहीं रुक पाई।"),
            new("I was at the bus stop. The signal was red and the second vehicle came fast and hit the first one.",
                "Main bus stop pe khada tha, signal red tha aur peeche se gaadi tez aayi aur thok di.",
                "मैं बस स्टॉप पर खड़ा था, सिग्नल लाल था और पीछे से गाड़ी तेज़ आई और टक्कर मार दी।"),
            ["Rear bumper cracked, boot lid dented, left tail lamp broken.",
             "Rear bumper and parking sensors damaged; boot does not close properly."],
            ["Rear mudguard broken, number plate bent, tail lamp cracked.",
             "Rear wheel rim bent and grab rail damaged."]),

        new(Scenario.LaneChange, 15, true, null, false, false, 0.8f,
            ["Side-swipe on the {area} main road, {city}: the insured {insured} and a {other} collided while changing lanes. Both drivers blame each other."],
            new("The other vehicle changed lanes without any indicator and hit my side.",
                "Dusri gaadi ne bina indicator diye lane badli aur side mein maar di.",
                "दूसरी गाड़ी ने बिना इंडिकेटर दिए लेन बदली और साइड में टक्कर मार दी।"),
            new("He was overtaking from the left side at high speed. It was his fault.",
                "Woh left side se tez overtake kar raha tha, galti uski hai.",
                "वह बाईं तरफ़ से तेज़ी से ओवरटेक कर रहा था, गलती उसकी है।"),
            new("Both vehicles were moving fast; I could not see who moved first.",
                "Dono gaadiyan tez thi, pehle kaun muda yeh dikha nahi.",
                "दोनों गाड़ियाँ तेज़ थीं, पहले कौन मुड़ा यह नहीं दिखा।"),
            ["Left front door and fender scraped, side mirror broken.",
             "Right side doors dented, ORVM assembly damaged."],
            ["Left crash guard bent, side panel scratched, indicator broken."]),

        new(Scenario.PotholeSkid, 12, false, null, false, false, 1.1f,
            ["Heavy rain near {area}, {city}. The insured {insured} skidded on a waterlogged pothole and hit the road divider.",
             "Road under repair near {area}, {city}; the insured {insured} went into an unmarked pothole at night and lost control."],
            new("It was raining heavily and the pothole was full of water, I could not see it.",
                "Bahut baarish ho rahi thi, gaddha paani se bhara tha, dikha hi nahi.",
                "बहुत बारिश हो रही थी, गड्ढा पानी से भरा था, दिखा ही नहीं।"),
            null,
            new("Many vehicles were slipping at that pothole since morning.",
                "Subah se us gaddhe pe kaafi gaadiyan fisal rahi thi.",
                "सुबह से उस गड्ढे पर कई गाड़ियाँ फिसल रही थीं।"),
            ["Front bumper torn, lower grille broken, front right wheel rim bent.",
             "Lower suspension arm damaged, wheel alignment out, front bumper cracked."],
            ["Front fork bent, headlamp broken, rider footrest damaged."]),

        new(Scenario.StrayAnimal, 10, false, null, false, false, 1.0f,
            ["A stray cow suddenly came onto the road near {area}, {city}. The insured {insured} braked hard, swerved and hit an electric pole.",
             "Stray dogs ran across the road at {area}, {city}; the insured {insured} swerved and hit a parked handcart."],
            new("An animal came in front of me suddenly. I swerved to save it and hit the side.",
                "Achanak jaanwar saamne aa gaya, bachane ke liye gaadi mod di aur takra gayi.",
                "अचानक जानवर सामने आ गया, बचाने के लिए गाड़ी मोड़ी और टकरा गई।"),
            null,
            new("Cattle sit on this road every evening and there is no street light.",
                "Yahan roz shaam ko jaanwar baithe rehte hain, street light bhi nahi hai.",
                "यहाँ रोज़ शाम को जानवर बैठे रहते हैं, स्ट्रीट लाइट भी नहीं है।"),
            ["Front bumper and bonnet dented, right headlamp broken; airbags did not deploy."],
            ["Handlebar bent, front mudguard broken; rider fell on the left side."]),

        new(Scenario.ParkedHitAndRun, 10, false, null, false, false, 0.6f,
            ["The insured {insured} was parked outside a shop in {area}, {city}. An unknown vehicle hit it and left; the owner found the damage later.",
             "CCTV near a society gate in {area}, {city} shows a tempo reversing into the parked insured {insured} at night; the plate is not readable."],
            new("I came back from the market and found the side damaged. Nobody left a note.",
                "Market se wapas aaya toh side pichki hui thi, koi bata ke nahi gaya.",
                "बाज़ार से वापस आया तो साइड दबी हुई थी, कोई बताकर नहीं गया।"),
            null,
            new("A white tempo hit the vehicle while reversing and drove away quickly.",
                "Ek safed tempo reverse karte hue thok ke bhaag gaya.",
                "एक सफ़ेद टेम्पो रिवर्स करते हुए टक्कर मारकर भाग गया।"),
            ["Right rear quarter panel dented, tail lamp cracked."],
            ["Side panel cracked, mirror broken, side stand bent."]),

        new(Scenario.TwoWheelerCutIn, 13, true, VehicleType.TwoWheeler, false, true, 0.9f,
            ["At the {area} junction, {city}, a {other} cut in front of the insured {insured}. The rider fell and was injured."],
            new("The bike suddenly came from the left and cut in front of me. I braked but still touched it.",
                "Bike achanak left se aayi aur aage ghus gayi, brake lagaya phir bhi lag gayi.",
                "बाइक अचानक बाईं तरफ़ से आई और आगे घुस गई, ब्रेक लगाया फिर भी लग गई।"),
            new("The vehicle was speeding and did not give me space at the junction.",
                "Gaadi bahut tez thi, junction pe jagah hi nahi di.",
                "गाड़ी बहुत तेज़ थी, जंक्शन पर जगह ही नहीं दी।"),
            new("The bike rider was weaving between vehicles before the junction.",
                "Bike wala junction se pehle gaadiyon ke beech se nikal raha tha.",
                "बाइक वाला जंक्शन से पहले गाड़ियों के बीच से निकल रहा था।"),
            ["Front bumper scratched, number plate bent, fog lamp cover broken."],
            ["Front mudguard cracked, brake lever broken."]),

        new(Scenario.Pedestrian, 8, false, null, true, false, 0.9f,
            ["A pedestrian crossing the road near the {area} bus stop, {city} was hit by the insured {insured} and taken to hospital."],
            new("The person crossed suddenly between two buses; I could not stop in time.",
                "Woh do buson ke beech se achanak road cross karne lage, main ruk nahi paaya.",
                "वह दो बसों के बीच से अचानक सड़क पार करने लगे, मैं रुक नहीं पाया।"),
            new("I was on the zebra crossing when the vehicle came fast.",
                "Main zebra crossing pe tha, gaadi tez aayi.",
                "मैं ज़ेबरा क्रॉसिंग पर था, गाड़ी तेज़ आई।"),
            new("The pedestrian was not on the zebra crossing, but the vehicle was also going fast.",
                "Pedestrian zebra crossing pe nahi tha, par gaadi bhi tez thi.",
                "पैदल यात्री ज़ेबरा क्रॉसिंग पर नहीं था, लेकिन गाड़ी भी तेज़ थी।"),
            ["Bonnet dented, windshield cracked on the left side."],
            ["Front mudguard broken, headlamp cracked."]),

        new(Scenario.WrongSide, 12, true, null, false, false, 1.4f,
            ["A {other} coming on the wrong side of the {area} flyover, {city} hit the insured {insured} head-on at low speed."],
            new("The other vehicle was on the wrong side of the flyover to avoid a U-turn.",
                "Dusri gaadi U-turn bachane ke liye ulti side se aa rahi thi.",
                "दूसरी गाड़ी यू-टर्न बचाने के लिए उलटी तरफ़ से आ रही थी।"),
            new("Everyone uses that side at night; there was no traffic.",
                "Raat ko sab wahi side use karte hain, traffic nahi tha.",
                "रात को सब वही साइड इस्तेमाल करते हैं, ट्रैफ़िक नहीं था।"),
            new("The vehicle was clearly on the wrong side; this happens here often.",
                "Gaadi saaf ulti side pe thi, yahan aisa aksar hota hai.",
                "गाड़ी साफ़ उलटी तरफ़ थी, यहाँ ऐसा अक्सर होता है।"),
            ["Front bumper, bonnet and both headlamps damaged; radiator leaking.",
             "Front end crushed, radiator and condenser damaged, airbags deployed."],
            ["Front wheel bent, fork damaged, fuel tank dented."]),
    ];

    public static readonly string[] InjuryNotes =
    [
        "Minor bruises on the left arm; first aid given at {hospital}.",
        "Hairline fracture in the right wrist; treated as outpatient at {hospital}.",
        "Head injury; admitted to {hospital} for 2 days for observation.",
        "Fracture of the left leg; admitted to {hospital} for surgery.",
    ];

    public static readonly string[] SurveyorNotes =
    [
        "Damage is consistent with the reported accident. Workshop estimate verified.",
        "Spot photos match the description. Labour charges revised down by 10%.",
        "Parts prices checked against the manufacturer list; depreciation applied as per policy.",
        "Vehicle inspected at the authorised workshop; two panels to be repaired, not replaced.",
    ];

    public const string PreExistingDamageSurveyorNote =
        "Rust and old paint repair found on the damaged panel; the damage is older than the reported accident.";

    public static readonly string[] CancelReasons =
    [
        "Claimant settled privately with the other party.",
        "Repair cost was below the deductible; claimant withdrew the claim.",
        "Claimant chose to keep the no-claim bonus and withdrew.",
    ];
}
