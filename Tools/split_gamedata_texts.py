import csv
import io
import os
import sys

LOCALES = ["en", "ru", "uk", "zh_cn", "es", "pt_br", "de", "fr", "ja", "pl", "ko", "tr", "zh_tw"]
DATA_DIRECTORY = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Docs", "Docs", "GameData")
TEXT_DIRECTORY_NAME = "Texts"
STATUS_COLUMNS = ["localization_status"]
LINE_TERMINATOR = "\r\n"

CATALOGS = {
    "Items": ("item", ["name", "description"]),
    "Food": ("food", ["name", "description"]),
    "Recipes": ("recipe", ["name"]),
    "Actions": ("action", ["name"]),
    "SocialActions": ("social", ["name"]),
    "Careers": ("career", ["name", "description"]),
    "Projects": ("project", ["name", "description"]),
    "Skills": ("skill", ["name", "description"]),
    "Traits": ("trait", ["name", "description"]),
    "Values": ("value", ["name", "description"]),
    "Interests": ("interest", ["name"]),
    "Housing": ("housing", ["name", "description"]),
    "Goals": ("goal", ["name"]),
    "Trends": ("trend", ["name"]),
    "EventRules": ("event_rule", ["name"]),
    "Emotions": ("emotion", ["name"]),
    "DialogueTemplates": ("dialogue", [""]),
    "NewsTemplates": ("news", ["title", "body"]),
    "StartingConditions": ("start", ["name"]),
    "Names": ("name_pool", ["name"]),
    "BusinessTypes": ("business", ["name"]),
    "Parameters": ("parameter", ["name"]),
    "AssetBindings": ("asset", ["name"]),
    "Clothing": ("clothing", ["name"]),
    "Employers": ("employer", ["name"]),
    "Services": ("service", ["name"]),
    "Activities": ("activity", ["name"]),
}

DIALOGUE_FIELD = "text"


def read_table(path):
    with open(path, "rb") as stream:
        raw = stream.read().decode("utf-8-sig")

    rows = list(csv.reader(io.StringIO(raw, newline="")))

    return rows[0], rows[1:]


def write_table(path, header, rows):
    buffer = io.StringIO(newline="")
    writer = csv.writer(buffer, lineterminator=LINE_TERMINATOR)
    writer.writerow(header)
    writer.writerows(rows)

    with open(path, "wb") as stream:
        stream.write(b"\xef\xbb\xbf" + buffer.getvalue().encode("utf-8"))


def field_columns(group):
    return [group + "_" + locale if group else locale for locale in LOCALES]


def row_prefix(catalog, prefix, record):
    if catalog == "Parameters":
        return prefix + "." + record["system"] + "." + record["key"]

    if catalog == "AssetBindings":
        return prefix + "." + record["definition_catalog"].replace(".csv", "").lower() + "." + record["logical_id"]

    return prefix + "." + record["id"]


def split_catalog(catalog, data_directory):
    prefix, groups = CATALOGS[catalog]
    path = os.path.join(data_directory, catalog + ".csv")
    header, rows = read_table(path)
    removed = set()

    for group in groups:
        removed.update(field_columns(group))

    if not removed.intersection(header):
        return False

    missing = [column for column in removed if column not in header]

    if missing:
        raise SystemExit(catalog + ": text columns are incomplete: " + ", ".join(missing))

    texts = []
    records = [dict(zip(header, row)) for row in rows]

    for record in records:
        base = row_prefix(catalog, prefix, record)

        for group in groups:
            field = DIALOGUE_FIELD if group == "" else group
            texts.append([base + "." + field] + [record[column] for column in field_columns(group)])

    removed.update(STATUS_COLUMNS)
    keep = [index for index, column in enumerate(header) if column not in removed]
    text_directory = os.path.join(data_directory, TEXT_DIRECTORY_NAME)
    os.makedirs(text_directory, exist_ok=True)
    write_table(os.path.join(text_directory, catalog + ".csv"), ["key"] + LOCALES, texts)
    write_table(path, [header[index] for index in keep], [[row[index] for index in keep] for row in rows])

    return True


def move_ui_strings(data_directory):
    source = os.path.join(data_directory, "UIStrings.csv")

    if not os.path.exists(source):
        return False

    header, rows = read_table(source)
    key_index = header.index("key")
    locale_indexes = [header.index(locale) for locale in LOCALES]
    texts = [[row[key_index]] + [row[index] for index in locale_indexes] for row in rows]
    text_directory = os.path.join(data_directory, TEXT_DIRECTORY_NAME)
    os.makedirs(text_directory, exist_ok=True)
    write_table(os.path.join(text_directory, "UIStrings.csv"), ["key"] + LOCALES, texts)
    os.remove(source)

    return True


def main():
    data_directory = os.path.abspath(sys.argv[1] if len(sys.argv) > 1 else DATA_DIRECTORY)
    changed = []

    for catalog in CATALOGS:
        if split_catalog(catalog, data_directory):
            changed.append(catalog)

    if move_ui_strings(data_directory):
        changed.append("UIStrings")

    print("split:", ", ".join(changed) if changed else "nothing to do")


if __name__ == "__main__":
    main()
