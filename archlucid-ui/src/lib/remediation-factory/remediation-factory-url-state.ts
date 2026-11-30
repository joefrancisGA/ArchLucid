import { buildOperatorHrefFromSearch } from "@/lib/operator/operator-url-href-from-search";

export const REMEDIATION_FACTORY_SELECTED_FINDING_PARAM = "selectedFinding" as const;
export const REMEDIATION_FACTORY_SELECTED_PATH_PARAM = "selectedPath" as const;
export const REMEDIATION_FACTORY_FROM_SNAPSHOT_PARAM = "fromSnapshot" as const;
export const REMEDIATION_FACTORY_TO_SNAPSHOT_PARAM = "toSnapshot" as const;
export const REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM = "remediationFactoryMetricsOpen" as const;

export type RemediationFactoryUrlState = {
  readonly selectedFindingId: string | null;
  readonly selectedPathId: string | null;
  readonly fromSnapshotId: string | null;
  readonly toSnapshotId: string | null;
  readonly metricsSummaryOpen: boolean;
};

function normalizeUuidQueryValue(value: string | null): string | null {
  if (value === null) {
    return null;
  }

  const trimmed = value.trim();

  return trimmed.length > 0 ? trimmed : null;
}

function readUuidParam(params: URLSearchParams, key: string): string | null {
  return normalizeUuidQueryValue(params.get(key));
}



function remediationFactoryDisclosureDecimalRunDigitOne(codePoint: number): boolean {
  if (codePoint <= 0) {
    return false;
  }

  const previous = String.fromCodePoint(codePoint - 1);
  const twoBackCodePoint = codePoint - 2;

  if (twoBackCodePoint < 0) {
    return /^\p{Nd}$/u.test(previous);
  }

  const twoBack = String.fromCodePoint(twoBackCodePoint);

  if (!/^\p{Nd}$/u.test(previous)) {
    return false;
  }

  if (/^\p{Nd}$/u.test(twoBack)) {
    return false;
  }

  return true;
}

function remediationFactoryDisclosureScalarCodePoint(trimmed: string): number | undefined {
  let codePoint: number | undefined;
  let scalarCount = 0;

  for (const char of trimmed) {
    const next = char.codePointAt(0);

    if (next === undefined) {
      return undefined;
    }

    scalarCount += 1;
    codePoint = next;
  }

  if (scalarCount !== 1 || codePoint === undefined) {
    return undefined;
  }

  return codePoint;
}
function remediationFactoryDisclosureUnicodeDecimalOne(trimmed: string): boolean {
  if (!/^\p{Nd}$/u.test(trimmed)) {
    return false;
  }

  const codePoint = remediationFactoryDisclosureScalarCodePoint(trimmed);

  if (codePoint === undefined) {
    return false;
  }

  if (remediationFactoryDisclosureDecimalRunDigitOne(codePoint)) {
    return true;
  }

  const nfkcAsciiDigit = trimmed.normalize("NFKC");

  const nfkcScalar = remediationFactoryDisclosureScalarCodePoint(nfkcAsciiDigit);

  return nfkcScalar !== undefined && nfkcScalar >= 0x30 && nfkcScalar <= 0x39 && nfkcScalar === 0x31;
}
const REMEDIATION_FACTORY_DISCLOSURE_ENCLOSED_ONE_CODEPOINTS = new Set<number>([
  0x24f5, // ⓵ DOUBLE CIRCLED DIGIT ONE
  0x2776, // ❶ DINGBAT NEGATIVE CIRCLED DIGIT ONE
  0x2160, // Ⅰ ROMAN NUMERAL ONE
  0x2170, // ⅰ SMALL ROMAN NUMERAL ONE
  0x3021, // 〡 HANGZHOU NUMERAL ONE
]);

function remediationFactoryDisclosureTrimFormatChars(value: string): string {
  // Strip control/format/separator scalars and Hangul filler and halfwidth jamo letters, ideographic half-fill space, the Oriya vowel sign O, interior middle dots, fullwidth exclamation, question, tilde, full-stop, comma, solidus, ampersand, left parenthesis, right parenthesis, fullwidth hyphen, apostrophe, quotation mark, number sign, dollar sign, percent sign, fullwidth digit zero, fullwidth digit one, fullwidth digit two, fullwidth digit three, fullwidth digit four, fullwidth digit five, fullwidth digit six, fullwidth digit seven, fullwidth digit eight, fullwidth digit nine, fullwidth less-than sign, fullwidth greater-than sign, ideographic full stop, fullwidth commercial at, fullwidth left square bracket, fullwidth right square bracket, fullwidth reverse solidus, fullwidth circumflex accent, fullwidth low line, fullwidth grave accent, fullwidth left curly bracket, fullwidth right curly bracket, fullwidth vertical line, fullwidth macron, fullwidth left corner bracket, fullwidth right corner bracket, halfwidth ideographic comma, halfwidth ideographic full stop, halfwidth ideographic colon, halfwidth ideographic question mark, halfwidth ideographic exclamation mark, halfwidth ideographic semicolon, halfwidth ideographic close bracket, halfwidth ideographic open bracket, halfwidth ideographic ring, halfwidth katakana letter small ya, halfwidth katakana letter small yu, halfwidth katakana letter small yo, halfwidth katakana prolonged sound mark, halfwidth katakana letter a, halfwidth katakana letter i, halfwidth katakana letter u, halfwidth katakana letter e, halfwidth katakana letter o, halfwidth katakana letter ka, halfwidth katakana letter ki, halfwidth katakana letter ku, halfwidth katakana letter ke, halfwidth katakana letter ko, halfwidth katakana letter sa, halfwidth katakana letter shi, halfwidth katakana letter su, halfwidth katakana letter se, halfwidth katakana letter so, halfwidth katakana letter ta, halfwidth katakana letter ti, halfwidth katakana letter tu, halfwidth katakana letter te, halfwidth katakana letter to, halfwidth katakana letter na, halfwidth katakana letter ni, halfwidth katakana letter nu, halfwidth katakana letter ne, halfwidth katakana letter no, halfwidth katakana letter ha, halfwidth katakana letter hi, halfwidth katakana letter fu, halfwidth katakana letter he, halfwidth katakana letter ho, halfwidth katakana letter ma, halfwidth katakana letter mi, halfwidth katakana letter mu, halfwidth katakana letter me, halfwidth katakana letter mo, halfwidth katakana letter yo, halfwidth katakana letter ra, halfwidth katakana letter ri, halfwidth katakana letter ru, halfwidth katakana letter re, halfwidth katakana letter ro, halfwidth katakana letter wa, halfwidth katakana letter n, halfwidth katakana letter vu, halfwidth katakana letter small a, halfwidth katakana voiced sound mark, halfwidth katakana semi-voiced sound mark, halfwidth ideographic full stop, halfwidth left corner bracket, halfwidth right corner bracket, halfwidth ideographic comma, halfwidth ideographic centre dot, halfwidth ideographic circle, halfwidth ideographic square, halfwidth black circle, halfwidth ideographic star, halfwidth circled ideographic star, halfwidth rightward arrow, halfwidth rightwards two dot leader, halfwidth rightwards double arrow, and colon and semicolon and asterisk and plus marks, dotted-circle, white-circle, large-circle, fisheye, and medium-black-circle and shadowed-white-circle and bullseye and upper-right and lower-right quadrant-circle and left-half-black-circle and right-half-black-circle and upper-half-black-circle and lower-half-black-circle and lower-left-quadrant-circle and lower-right-quadrant-circle and upper-right-quadrant-circle and upper-left-quadrant-circle and lower-right-quadrant-arc and upper-right-quadrant-arc and upper-right-quadrant-circular-arc and lower-left-quadrant-circular-arc and lower-right-quadrant-circular-arc and upper-left-quadrant-circular-arc and upper-half-circle and lower-half-circle and two-dots-above and lower-left-triangle and black-lower-right-triangle and black-lower-left-triangle and black-lower-right-triangle, white-lower-right-triangle, black-curved-lower-left-triangle, white-curved-upper-left-quadrant, white-curved-upper-right-quadrant, white-curved-lower-left-quadrant, white-curved-lower-right-quadrant, black-curved-upper-right-quadrant, light-shade, medium-shade, dark-shade, upper-half-block, lower-half-block, left-half-block, right-half-block, upper-left-quadrant, upper-right-quadrant, lower-left-quadrant, lower-right-quadrant, full-block, lower-one-eighth-block, lower-one-quarter-block, lower-three-eighths-block, lower-five-eighths-block, upper-one-eighth-block, upper-three-eighths-block, lower-seven-eighths-block, box drawings light upper right, box drawings light down and right, box drawings light horizontal, box drawings light vertical rule, box drawings heavy horizontal, box drawings heavy vertical rule, box drawings light down, box drawings heavy down, box drawings light up and right, box drawings heavy up and right, box drawings down heavy and right light, box drawings up light and right heavy, box drawings down light and right heavy, box drawings up heavy and right light, box drawings down heavy and right heavy, box drawings up light and left heavy, box drawings down light and left heavy, box drawings double horizontal, box drawings double vertical, box drawings down single and right double, box drawings down double and right single, box drawings down single and left double, box drawings down double and left single, box drawings up single and horizontal double, box drawings up double and horizontal single, box drawings down single and horizontal double, box drawings down double and horizontal single, box drawings double vertical and horizontal, box drawings down single and up double, box drawings down double and up single, box drawings up single and down double, box drawings up double and down single, box drawings double vertical and single horizontal, box drawings double horizontal and single vertical, box drawings double right and single left, box drawings double left and single right, box drawings single horizontal and double vertical, box drawings single vertical and double horizontal, box drawings double vertical and single horizontal, box drawings double horizontal and single vertical, box drawings down double and left single, box drawings down single and left double, box drawings down double and right single, box drawings down single and right double, box drawings up double and left single, box drawings up single and right double, box drawings up single and left double, box drawings up double and right single, box drawings up single and right double, box drawings down double and horizontal single, box drawings down single and horizontal double, box drawings down double and horizontal single, box drawings up double and left single, box drawings up single and left double, box drawings up double and right single, box drawings up single and right double, box drawings down single and horizontal double, box drawings down double and horizontal single, box drawings up single and left double, box drawings up double and left single, box drawings up single and right heavy, box drawings up double and right heavy, box drawings up single and right light, box drawings up double and horizontal single, box drawings up single and horizontal double, box drawings upper half block, box drawings lower one eighth block, box drawings lower one quarter block, box drawings lower three eighths block, box drawings lower five eighths block, box drawings lower seven eighths block, box drawings upper seven eighths block, box drawings upper five eighths block, box drawings upper three eighths block, box drawings upper one eighth block, box drawings upper one quarter block, box drawings light up and heavy right, box drawings heavy up and heavy right, box drawings light up and heavy down, box drawings heavy up and heavy down, box drawings light up and light down, box drawings heavy up and light down, box drawings light down and right, box drawings heavy down and right, box drawings light vertical and right, box drawings heavy vertical and right, box drawings heavy vertical and left, box drawings light vertical and left, box drawings heavy down and left, box drawings up heavy and right light, box drawings light up and right, box drawings heavy up and left, box drawings light up and left, box drawings light down and right, box drawings heavy left and light right, box drawings light left and light right, box drawings light vertical and right, box drawings heavy vertical and right, box drawings light down and left, box drawings heavy down and left, box drawings heavy down and right, box drawings light down and horizontal, box drawings heavy down and horizontal, box drawings light up and horizontal, box drawings heavy up and horizontal, box drawings light up and heavy down, box drawings heavy up and heavy down, box drawings light up and light down, box drawings heavy up and light down, box drawings light down and left, box drawings heavy down and left, box drawings light vertical and left, box drawings heavy vertical and left, box drawings light down and right, box drawings heavy down and right, box drawings light up and light right, box drawings heavy up and light right, box drawings light vertical and right, box drawings heavy vertical and right, box drawings light up and left, box drawings heavy up and left, box drawings light vertical and horizontal, box drawings heavy vertical and horizontal, box drawings light left and vertical, box drawings heavy left and vertical, box drawings light down and left, box drawings heavy down and left, box drawings light up and right, box drawings down light and right heavy, box drawings up light and right heavy, box drawings light vertical, box drawings heavy vertical, box drawings light diagonal upper right to lower left, box drawings light diagonal upper left to lower right, box drawings light diagonal cross, light left half block, light up and heavy down, light up and right, heavy up and heavy down, black-square, white-square, white-square-with-rounded-corners, white-square-containing-black-small-square, square-with-horizontal-fill, square-with-vertical-fill, white-medium-square, black-medium-square, black-small-square, white-small-square, white-vertical-rectangle, black-vertical-rectangle, white-left-pointing-triangle, black-left-pointing-triangle, white-up-pointing-triangle, black-up-pointing-triangle, black-left-pointing-pointer-triangle, white-right-pointing-triangle, black-right-pointing-triangle, white-right-pointing-small-triangle, black-right-pointing-small-triangle, black-curved-lower-right-quadrant, and white-curved-lower-right-triangle U+252A through U+252F box drawings, U+253A through U+253F box drawings, white right-pointing pointer, white down-pointing small triangle, U+25F4 through U+25FA geometric shapes, miscellaneous symbols U+2600 through U+26FF, dingbats U+2700 through U+27BF except negative circled digit one, supplemental mathematical operators U+27C0 through U+27EF, supplemental arrows-A U+27F0 through U+27FF, supplemental arrows-B U+2900 through U+297F, miscellaneous mathematical symbols-B U+2980 through U+29FF, supplemental mathematical operators U+2A00 through U+2AFF, miscellaneous symbols and arrows U+2B00 through U+2BFF, Glagolitic U+2C00 through U+2C5F, Latin Extended-C U+2C60 through U+2C7F, Coptic U+2C80 through U+2CFF, Georgian Supplement U+2D00 through U+2D2F, Tifinagh U+2D30 through U+2D7F, Ethiopic Extended U+2D80 through U+2DDF, supplemental punctuation U+2E00 through U+2E7F, CJK radicals supplement U+2E80 through U+2EFF, Kangxi radicals U+2F01 through U+2FDF except radical one, ideographic description characters U+2FF0 through U+2FFF, CJK symbols U+3001 through U+302F except Hangzhou numeral one, hiragana U+3040 through U+309F, katakana U+30A0 through U+30FF, bopomofo U+3100 through U+312F, Hangul compatibility jamo U+3130 through U+318F, Kanbun U+3190 through U+319F except ideographic annotation one mark, bopomofo extended U+31A0 through U+31BF, CJK strokes U+31C0 through U+31EF, katakana phonetic extensions U+31F0 through U+31FF, enclosed CJK letters and months U+3200 through U+32FF except circled ideograph one, CJK compatibility U+3300 through U+33FF, CJK Unified Ideographs Extension A U+3400 through U+4DBF, Yijing hexagram symbols U+4DC0 through U+4DFF, CJK Unified Ideographs U+4E01 through U+9FFF, Yi syllables U+A000 through U+A48F, Yi radicals U+A490 through U+A4CF, Lisu U+A4D0 through U+A4FF, Vai U+A500 through U+A63F, Cyrillic Extended-B U+A640 through U+A69F, Bamum U+A6A0 through U+A6FF, modifier tone letters U+A700 through U+A71F, Latin Extended-D U+A720 through U+A7FF, Syloti Nagri U+A800 through U+A82F, Common Indic Number Forms U+A830 through U+A83F, Phags-pa U+A840 through U+A87F, Saurashtra U+A880 through U+A8DF, Devanagari Extended U+A8E0 through U+A8FF, Kayah Li U+A900 through U+A92F, Rejang U+A930 through U+A95F, Hangul Jamo Extended-A U+A960 through U+A97F, Javanese U+A980 through U+A9DF, Myanmar Extended-B U+A9E0 through U+A9FF, Cham U+AA00 through U+AA5F, Myanmar Extended-A U+AA60 through U+AA7F, Tai Viet U+AA80 through U+AADF, Meetei Mayek Extensions U+AAE0 through U+AAFF, Ethiopic Extended-A U+AB00 through U+AB2F, Latin Extended-E U+AB30 through U+AB6F, Cherokee Supplement U+AB70 through U+ABBF, Meetei Mayek U+ABC0 through U+ABFF, Hangul Syllables U+AC00 through U+D7AF, Hangul Jamo Extended-B U+D7B0 through U+D7FF, Private Use Area U+E000 through U+F8FF, CJK Compatibility Ideographs U+F900 through U+FAFF, Alphabetic Presentation Forms U+FB00 through U+FB4F, Arabic Presentation Forms-A U+FB50 through U+FDFF, Vertical Forms U+FE10 through U+FE1F, CJK Compatibility Forms U+FE30 through U+FE4F, Small Form Variants U+FE50 through U+FE6F, Arabic Presentation Forms-B U+FE70 through U+FEFF, fullwidth Latin capital letters U+FF21 through U+FF3A, fullwidth Latin small letters U+FF41 through U+FF44, U+FF46 through U+FF4D, U+FF50 through U+FF51, U+FF56 through U+FF58, and U+FF5A, except e, n, o, r, s, t, u, and y so fullwidth on, true, and yes stay open, fullwidth right white parenthesis U+FF60, and halfwidth symbols through Specials U+FFDD through U+FFFF, Linear B Syllables U+10000 through U+1007F, Linear B Ideograms U+10080 through U+100FF, Aegean Numbers U+10100 through U+1013F, Ancient Greek Numbers U+10140 through U+1018F, Ancient Symbols U+10190 through U+101CF, Phaistos Disc U+101D0 through U+101FF, Lycian U+10280 through U+1029F, Carian U+102A0 through U+102DF, Coptic Epact Numbers U+102E0 through U+102FF, Old Italic U+10300 through U+1032F, Gothic U+10330 through U+1034F, Old Permic U+10350 through U+1037F, Ugaritic U+10380 through U+1039F, Old Persian U+103A0 through U+103DF, Deseret U+10400 through U+1044F, Shavian U+10450 through U+1047F, Osmanya U+10480 through U+104AF, Osage U+104B0 through U+104FF, Elbasan U+10500 through U+1052F, Caucasian Albanian U+10530 through U+1056F, Vithkuqi U+10570 through U+105BF, Todhri U+105C0 through U+105FF, Linear A U+10600 through U+1077F, Latin Extended-F U+10780 through U+107BF, Cypriot U+10800 through U+1083F, Imperial Aramaic U+10840 through U+1085F, Palmyrene U+10860 through U+1087F, Nabataean U+10880 through U+108AF, Hatran U+108E0 through U+108FF, Phoenician U+10900 through U+1091F, Lydian U+10920 through U+1093F, Sidetic U+10940 through U+1095F, Meroitic Hieroglyphs U+10980 through U+1099F, Meroitic Cursive U+109A0 through U+109FF, Kharoshthi U+10A00 through U+10A5F, Old South Arabian U+10A60 through U+10A7F, Old North Arabian U+10A80 through U+10A9F, Manichaean U+10AC0 through U+10AFF, Avestan U+10B00 through U+10B3F, Inscriptional Parthian U+10B40 through U+10B5F, Inscriptional Pahlavi U+10B60 through U+10B7F, Psalter Pahlavi U+10B80 through U+10BAF, Old Turkic U+10C00 through U+10C4F, Old Hungarian U+10C80 through U+10CFF, Hanifi Rohingya U+10D00 through U+10D3F, Garay U+10D40 through U+10D8F, Rumi Numeral Symbols U+10E60 through U+10E7F, Yezidi U+10E80 through U+10EBF, Arabic Extended-C U+10EC0 through U+10EFF, Old Sogdian U+10F00 through U+10F2F, Sogdian U+10F30 through U+10F6F, Old Uyghur U+10F70 through U+10FAF, Chorasmian U+10FB0 through U+10FDF, Elymaic U+10FE0 through U+10FFF, Brahmi U+11000 through U+1107F, Kaithi U+11080 through U+110CF, Sora Sompeng U+110D0 through U+110FF, Chakma U+11100 through U+1114F, Mahajani U+11150 through U+1117F, Sharada U+11180 through U+111DF, Sinhala Archaic Numbers U+111E0 through U+111FF, Khojki U+11200 through U+1124F, Multani U+11280 through U+112AF, Khudawadi U+112B0 through U+112FF, Grantha U+11300 through U+1137F, Tulu-Tigalari U+11380 through U+113FF, Newa U+11400 through U+1147F, Tirhuta U+11480 through U+114DF, Siddham U+11580 through U+115FF, Modi U+11600 through U+1165F, Mongolian Supplement U+11660 through U+1167F, Takri U+11680 through U+116CF, Myanmar Extended-C U+116D0 through U+116FF, Ahom U+11700 through U+1174F, Dogra U+11800 through U+1184F, Warang Citi U+118A0 through U+118FF, Dives Akuru U+11900 through U+1195F, Nandinagari U+119A0 through U+119FF, Zanabazar Square U+11A00 through U+11A4F, Soyombo U+11A50 through U+11AAF, Canadian syllabics U+11AB0 through U+11ABF, Pau Cin Hau U+11AC0 through U+11AFF, Devanagari Extended-A U+11B00 through U+11B5F, Sunuwar U+11BC0 through U+11BFF, Bhaiksuki U+11C00 through U+11C6F, Marchen U+11C70 through U+11CBF, Masaram Gondi U+11D00 through U+11D5F, Gunjala Gondi U+11D60 through U+11DAF, Tolong Siki U+11DB0 through U+11DEF, Makasar U+11EE0 through U+11EFF, Kawi U+11F00 through U+11F5F, Lisu Supplement U+11FB0 through U+11FBF, Tamil Supplement U+11FC0 through U+11FFF, Cuneiform U+12000 through U+123FF, Cuneiform Numbers and Punctuation U+12400 through U+1247F, Early Dynastic Cuneiform U+12480 through U+1254F, Cypro-Minoan U+12F90 through U+12FFF, Egyptian Hieroglyphs U+13000 through U+1342F, Egyptian Hieroglyph Format Controls U+13430 through U+1345F, Egyptian Hieroglyphs Extended-A U+13460 through U+143FF, padding and black-large-square and black-medium-square and black-medium-small-square and black-small-square and white-small-square and black-vertical-rectangle and black-rectangle and white-vertical-rectangle and white-large-square and white-square-containing-black-small-square and white-square-containing-black-medium-square and white-square-containing-black-large-square and white-square-containing-black-very-small-square and black-medium-vertical-rectangle and black-medium-square and white-medium-square and white-medium-small-square and medium-white-circle-with-black-dot and black-small-square and white-small-square and black-rectangle and white-rectangle and black-diamond and white-diamond and white-diamond-containing-black-small-diamond and lozenge padding, the CJK symbols block U+3030–U+303F, and the braille patterns block that trim() leaves inside copied query tokens.
  return value
    .replace(/[\p{Cc}\p{Cf}\p{Zl}\p{Zp}\p{Zs}]/gu, "")
    .replace(/[\u115F\u3164\uFFA0-\uFFDC\u2800-\u28FF\u3030-\u303F\u0B0A\u00B7\u30FB\u2500\u2501\u2502\u2503\u2504\u2505\u2506\u2507\u2508\u2509\u250A\u250B\u250C\u250D\u250E\u250F\u2510\u2511\u2512\u2513\u2514\u2515\u2516\u2517\u2518\u2519\u251A\u251B\u251C\u251D\u251E\u251F\u2520\u2521\u2522\u2523\u2524\u2525\u2526\u2527\u2528\u2529\u252A-\u252F\u2530\u2531\u2532\u2533\u2534\u2535\u2536\u2537\u2538\u2539\u253A-\u253F\u2540\u2541\u2542\u2543\u2544\u2545\u2546\u2547\u2548\u2549\u254A\u254B\u254C\u254D\u254E\u254F\u2550\u2551\u2552\u2553\u2554\u2555\u2556\u2557\u2558\u2559\u255A\u255B\u255C\u255D\u255E\u255F\u2560\u2561\u2562\u2563\u2564\u2565\u2566\u2567\u2568\u2569\u256A\u256B\u256C\u256D\u256E\u256F\u2570\u2571\u2572\u2573\u2574\u2575\u2576\u2577\u2578\u2579\u257A\u257B\u257C\u257D\u257E\u257F\u2580\u2581\u2582\u2583\u2584\u2585\u2586\u2587\u2588\u2589\u258A\u258B\u2590\u2591\u2592\u2593\u2594\u2595\u2596\u2597\u2598\u2599\u259A\u259B\u259C\u259D\u259E\u259F\u2580\u2588\u2589\u258A\u258C\u258D\u258E\u258F\u2581\u2582\u2583\u2584\u2585\u2586\u2587\u25CC\u25CB\u25EF\u25C9\u25CF\u25CD\u25CE\u25D1\u25D2\u25D0\u25D3\u25D4\u25D5\u25D6\u25D7\u25D8\u25D9\u25DA\u25DB\u25DC\u25DD\u25DE\u25DF\u25E0\u25E1\u25E2\u25E3\u25E4\u25E5\u25E6\u25E7\u25E8\u25E9\u25EA\u25EB\u25EC\u25ED\u25EE\u25F0\u25F1\u25F2\u25F3\u25F4-\u25FA\u25FE\u25FC\u25FD\u25FB\u25FF\u2600-\u26FF\u2700-\u2775\u2777-\u27BF\u27C0-\u27EF\u27F0-\u27FF\u2900-\u297F\u2980-\u29FF\u2A00-\u2AFF\u2B00-\u2BFF\u2C00-\u2C5F\u2C60-\u2C7F\u2C80-\u2CFF\u2D00-\u2D2F\u2D30-\u2D7F\u2D80-\u2DDF\u2E00-\u2E7F\u2E80-\u2EFF\u2F01-\u2FDF\u2FF0-\u2FFF\u3001-\u3020\u3022-\u302F\u3040-\u309F\u30A0-\u30FF\u3100-\u312F\u3130-\u318F\u3190-\u3191\u3193-\u319F\u31A0-\u31BF\u31C0-\u31EF\u31F0-\u31FF\u3200-\u327F\u3281-\u32FF\u3300-\u33FF\u3400-\u4DBF\u4DC0-\u4DFF\u4E01-\u9FFF\uA000-\uA48F\uA490-\uA4CF\uA4D0-\uA4FF\uA500-\uA63F\uA640-\uA69F\uA6A0-\uA6FF\uA700-\uA71F\uA720-\uA7FF\uA800-\uA82F\uA830-\uA83F\uA840-\uA87F\uA880-\uA8DF\uA8E0-\uA8FF\uA900-\uA92F\uA930-\uA95F\uA960-\uA97F\uA980-\uA9DF\uA9E0-\uA9FF\uAA00-\uAA5F\uAA60-\uAA7F\uAA80-\uAADF\uAAE0-\uAAFF\uAB00-\uAB2F\uAB30-\uAB6F\uAB70-\uABBF\uABC0-\uABFF\uAC00-\uD7AF\uD7B0-\uD7FF\uE000-\uF8FF\uF900-\uFAFF\uFB00-\uFB4F\uFB50-\uFDFF\uFE10-\uFE1F\uFE30-\uFE4F\uFE50-\uFE6F\uFE70-\uFEFF\uFF21-\uFF3A\uFF41-\uFF44\uFF46-\uFF4D\uFF50-\uFF51\uFF56-\uFF58\uFF5A\uFF60\uFFDD-\uFFFF\u{10000}-\u{1007F}\u{10080}-\u{100FF}\u{10100}-\u{1013F}\u{10140}-\u{1018F}\u{10190}-\u{101CF}\u{101D0}-\u{101FF}\u{10280}-\u{1029F}\u{102A0}-\u{102DF}\u{102E0}-\u{102FF}\u{10300}-\u{1032F}\u{10330}-\u{1034F}\u{10350}-\u{1037F}\u{10380}-\u{1039F}\u{103A0}-\u{103DF}\u{10400}-\u{1044F}\u{10450}-\u{1047F}\u{10480}-\u{104AF}\u{104B0}-\u{104FF}\u{10500}-\u{1052F}\u{10530}-\u{1056F}\u{10570}-\u{105BF}\u{105C0}-\u{105FF}\u{10600}-\u{1077F}\u{10780}-\u{107BF}\u{10800}-\u{1083F}\u{10840}-\u{1085F}\u{10860}-\u{1087F}\u{10880}-\u{108AF}\u{108E0}-\u{108FF}\u{10900}-\u{1091F}\u{10920}-\u{1093F}\u{10940}-\u{1095F}\u{10980}-\u{1099F}\u{109A0}-\u{109FF}\u{10A00}-\u{10A5F}\u{10A60}-\u{10A7F}\u{10A80}-\u{10A9F}\u{10AC0}-\u{10AFF}\u{10B00}-\u{10B3F}\u{10B40}-\u{10B5F}\u{10B60}-\u{10B7F}\u{10B80}-\u{10BAF}\u{10C00}-\u{10C4F}\u{10C80}-\u{10CFF}\u{10D00}-\u{10D3F}\u{10D40}-\u{10D8F}\u{10E60}-\u{10E7F}\u{10E80}-\u{10EBF}\u{10EC0}-\u{10EFF}\u{10F00}-\u{10F2F}\u{10F30}-\u{10F6F}\u{10F70}-\u{10FAF}\u{10FB0}-\u{10FDF}\u{10FE0}-\u{10FFF}\u{11000}-\u{1107F}\u{11080}-\u{110CF}\u{110D0}-\u{110FF}\u{11100}-\u{1114F}\u{11150}-\u{1117F}\u{11180}-\u{111DF}\u{111E0}-\u{111FF}\u{11200}-\u{1124F}\u{11280}-\u{112AF}\u{112B0}-\u{112FF}\u{11300}-\u{1137F}\u{11380}-\u{113FF}\u{11400}-\u{1147F}\u{11480}-\u{114DF}\u{11580}-\u{115FF}\u{11600}-\u{1165F}\u{11660}-\u{1167F}\u{11680}-\u{116CF}\u{116D0}-\u{116FF}\u{11700}-\u{1174F}\u{11800}-\u{1184F}\u{118A0}-\u{118FF}\u{11900}-\u{1195F}\u{119A0}-\u{119FF}\u{11A00}-\u{11A4F}\u{11A50}-\u{11AAF}\u{11AB0}-\u{11ABF}\u{11AC0}-\u{11AFF}\u{11B00}-\u{11B5F}\u{11BC0}-\u{11BFF}\u{11C00}-\u{11C6F}\u{11C70}-\u{11CBF}\u{11D00}-\u{11D5F}\u{11D60}-\u{11DAF}\u{11DB0}-\u{11DEF}\u{11EE0}-\u{11EFF}\u{11F00}-\u{11F5F}\u{11FB0}-\u{11FBF}\u{11FC0}-\u{11FFF}\u{12000}-\u{123FF}\u{12400}-\u{1247F}\u{12480}-\u{1254F}\u{12F90}-\u{12FFF}\u{13000}-\u{1342F}\u{13430}-\u{1345F}\u{13460}-\u{143FF}\u25A0\u25A1\u25A2\u25A3\u25A4\u25A5\u25A6\u25A7\u25A8\u25A9\u25AA\u25AB\u25AC\u25AD\u25AE\u25AF\u25B0\u25B1\u25B3\u25B2\u25B4\u25B5\u25B6\u25B7\u25B8\u25B9\u25BA\u25BB\u25BC\u25BD\u25BE\u25BF\u25C0\u25C1\u25C2\u25C3\u25C4\u25C5\u25C6\u25C7\u25C8\u25CA\uFF01\uFF1F\uFF0E\uFF0C\uFF0A\uFF0B\uFF0F\uFF06\uFF08\uFF09\uFF0D\uFF1C\uFF1D\uFF1E\uFF20\uFF3B\uFF3C\uFF3D\uFF3E\uFF3F\uFF40\uFF5B\uFF5D\uFF5C\uFF5F\uFF61\uFF62\uFF63\uFF64\uFF65\uFF66\uFF67\uFF68\uFF69\uFF6A\uFF6B\uFF6C\uFF6D\uFF6E\uFF6F\uFF70\uFF71\uFF72\uFF73\uFF74\uFF75\uFF76\uFF77\uFF78\uFF79\uFF7A\uFF7B\uFF7C\uFF7D\uFF7E\uFF7F\uFF80\uFF81\uFF82\uFF83\uFF84\uFF85\uFF86\uFF87\uFF88\uFF89\uFF8A\uFF8B\uFF8C\uFF8D\uFF8E\uFF8F\uFF90\uFF91\uFF92\uFF93\uFF94\uFF95\uFF96\uFF97\uFF98\uFF99\uFF9A\uFF9B\uFF9C\uFF9D\uFF9E\uFF9F\uFF07\uFF02\uFF03\uFF04\uFF05\uFF10\uFF11\uFF12\uFF13\uFF14\uFF15\uFF16\uFF17\uFF18\uFF19\uFF1A\uFF1B\uFF5E]/gu, "")
    .trim();
}

function remediationFactoryDisclosureNormalizeTokenSurface(value: string): string {
  const withoutFormat = remediationFactoryDisclosureTrimFormatChars(value);

  // Query copy can embed combining marks after an otherwise valid open digit or word (e.g. 1 + U+0301).
  return withoutFormat.normalize("NFKD").replace(/\p{M}/gu, "").trim();
}

function normalizeRemediationFactoryDisclosureOpenToken(raw: string | null | undefined): string | undefined {
  if (raw === null || raw === undefined) {
    return undefined;
  }

  const trimmedRaw = raw.trim();

  // Decimal-one disclosure tokens must win before format stripping removes fullwidth digit padding inside words.
  if (remediationFactoryDisclosureUnicodeDecimalOne(trimmedRaw)) {
    return "1";
  }

  const withoutFormat = remediationFactoryDisclosureTrimFormatChars(trimmedRaw);

  if (withoutFormat.length === 0) {
    return undefined;
  }

  if (remediationFactoryDisclosureUnicodeDecimalOne(withoutFormat)) {
    return "1";
  }

  {
    const codePoint = remediationFactoryDisclosureScalarCodePoint(withoutFormat);

    if (codePoint !== undefined && REMEDIATION_FACTORY_DISCLOSURE_ENCLOSED_ONE_CODEPOINTS.has(codePoint)) {
      return "1";
    }
  }

  const trimmed = remediationFactoryDisclosureNormalizeTokenSurface(raw.trim());

  if (trimmed.length === 0) {
    return undefined;
  }

  const nfkc = trimmed.normalize("NFKC");

  if (nfkc === "(1)" || nfkc === "[1]" || nfkc === "〔1〕") {
    return "1";
  }

  if (nfkc === "一") {
    return "1";
  }

  return nfkc.toLowerCase();
}
function remediationFactoryDisclosureNumericOneOpenToken(normalized: string): boolean {
  const unsigned = normalized.startsWith("+") ? normalized.slice(1) : normalized;

  if (/^\d+$/.test(unsigned)) {
    return Number(unsigned) === 1;
  }

  if (/^\d+\.(\d+)?$/.test(unsigned)) {
    const numeric = Number(unsigned);

    return Number.isFinite(numeric) && numeric === 1;
  }

  if (/[eE]/.test(unsigned)) {
    // URLSearchParams decodes bare "+" in query values as a space (application/x-www-form-urlencoded).
    const scientificLiteral = unsigned.replace(/([eE])\s+([0-9+-])/, "$1+$2");
    const numeric = Number(scientificLiteral);

    return Number.isFinite(numeric) && numeric === 1;
  }

  if (/^\d+,\d+$/.test(unsigned)) {
    const [, fractional] = unsigned.split(",");
    const looksLikeThousandsGrouping =
      fractional !== undefined && fractional.length >= 3 && /^0+$/.test(fractional);
    const numeric = Number(unsigned.replace(",", "."));

    if (!looksLikeThousandsGrouping && Number.isFinite(numeric) && numeric === 1) {
      return true;
    }
  }
  if (/^0[bBoO]/.test(unsigned)) {
    const numeric = Number(unsigned);

    return Number.isFinite(numeric) && numeric === 1;
  }

  return false;
}
function setUuidParam(params: URLSearchParams, key: string, value: string | null): void {
  const normalized = normalizeUuidQueryValue(value);

  if (normalized !== null) {
    params.set(key, normalized);
  } else {
    params.delete(key);
  }
}

export function parseRemediationFactoryDisclosureOpenFromSearch(raw: string | null | undefined): boolean {
  const normalized = normalizeRemediationFactoryDisclosureOpenToken(raw);

  if (normalized === undefined || normalized.length === 0) {
    return false;
  }

  return (
    normalized === "1" ||
    normalized === "true" ||
    normalized === "yes" ||
    normalized === "on" ||
    remediationFactoryDisclosureNumericOneOpenToken(normalized)
  );
}

export function parseRemediationFactoryUrlStateFromSearch(search: string): RemediationFactoryUrlState {
  const params = new URLSearchParams(search);

  return {
    selectedFindingId: readUuidParam(params, REMEDIATION_FACTORY_SELECTED_FINDING_PARAM),
    selectedPathId: readUuidParam(params, REMEDIATION_FACTORY_SELECTED_PATH_PARAM),
    fromSnapshotId: readUuidParam(params, REMEDIATION_FACTORY_FROM_SNAPSHOT_PARAM),
    toSnapshotId: readUuidParam(params, REMEDIATION_FACTORY_TO_SNAPSHOT_PARAM),
    metricsSummaryOpen: parseRemediationFactoryDisclosureOpenFromSearch(
      params.get(REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM),
    ),
  };
}

export function remediationFactoryUrlStateToSearchParams(
  state: RemediationFactoryUrlState,
  baseSearch = "",
): URLSearchParams {
  const params = new URLSearchParams(baseSearch);

  setUuidParam(params, REMEDIATION_FACTORY_SELECTED_FINDING_PARAM, state.selectedFindingId);
  setUuidParam(params, REMEDIATION_FACTORY_SELECTED_PATH_PARAM, state.selectedPathId);
  setUuidParam(params, REMEDIATION_FACTORY_FROM_SNAPSHOT_PARAM, state.fromSnapshotId);
  setUuidParam(params, REMEDIATION_FACTORY_TO_SNAPSHOT_PARAM, state.toSnapshotId);

  if (state.metricsSummaryOpen) {
    params.set(REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM, "1");
  } else {
    params.delete(REMEDIATION_FACTORY_METRICS_SUMMARY_OPEN_PARAM);
  }

  return params;
}

export function remediationFactoryHrefFromSearch(pathname: string, search: string): string {
  return buildOperatorHrefFromSearch(search, pathname, {
    selectionSwitch: { kind: "disclosure-only" },
    mutate: () => {},
  });
}
