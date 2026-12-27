import { mkdirSync, readdirSync, readFileSync, writeFileSync } from "node:fs";
import { dirname, extname, join } from "node:path";
import { fileURLToPath } from "node:url";

const siteFolder = dirname(fileURLToPath(import.meta.url));
const packageRoot = join(siteFolder, "..", "..");
const version = JSON.parse(readFileSync(join(packageRoot, "package.json"), "utf8")).version;
const repository = "https://github.com/meepifiev/elora-sdk";
const installUrl = repository + ".git";
const updated = new Date().toISOString().slice(0, 10);
const siteUrl = "https://meepifiev.github.io/elora-sdk/";
const mimeTypes = { ".png": "image/png", ".jpg": "image/jpeg", ".svg": "image/svg+xml" };
const referenceTypes = ["AdResult", "PurchaseResult", "DataState", "Capability", "DeviceType", "ModuleState", "PlatformId", "Language"];
const referenceStructs = ["LeaderboardEntry", "LeaderboardPage", "ProductPrice"];

function escapeHtml(text) {
  return text.replace(/&/g, "&amp;").replace(/</g, "&lt;").replace(/>/g, "&gt;");
}

function unescapeHtml(text) {
  return text.replace(/&lt;/g, "<").replace(/&gt;/g, ">").replace(/&quot;/g, "\"").replace(/&nbsp;/g, " ").replace(/&amp;/g, "&");
}

function example(name) {
  return escapeHtml(readFileSync(join(packageRoot, "Samples~", "Examples", name + ".cs"), "utf8").trimEnd());
}

function image(path) {
  return "data:" + mimeTypes[extname(path)] + ";base64," + readFileSync(join(packageRoot, path)).toString("base64");
}

function inline(html) {
  const text = html
    .replace(/<code>([\s\S]*?)<\/code>/g, (match, code) => "`" + code + "`")
    .replace(/<b>([\s\S]*?)<\/b>/g, (match, bold) => "**" + bold + "**")
    .replace(/<br\s*\/?>/g, ", ")
    .replace(/<[^>]+>/g, "");
  return unescapeHtml(text).replace(/\s+/g, " ").trim();
}

function tableRows(html) {
  return [...html.matchAll(/<tr>([\s\S]*?)<\/tr>/g)].map((row) => [...row[1].matchAll(/<t[hd][^>]*>([\s\S]*?)<\/t[hd]>/g)].map((cell) => inline(cell[1])));
}

function sectionBlocks(sectionHtml) {
  const blocks = [];
  const pattern = /<(h3|p|ul|ol|pre|table)(\s[^>]*)?>([\s\S]*?)<\/\1>|<div class="note[^"]*">[\s\S]*?<span>([\s\S]*?)<\/span><\/div>|<a class="aifile[^"]*" href="([^"]+)"[^>]*><b>([\s\S]*?)<\/b><span>([\s\S]*?)<\/span><\/a>/g;

  for (const match of sectionHtml.matchAll(pattern)) {
    const [, tag, attributes, body, note, fileLink, fileTitle, fileText] = match;

    if (fileLink !== undefined) {
      blocks.push({ type: "link", url: siteUrl + fileLink, title: inline(fileTitle.replace(/<em>[\s\S]*?<\/em>/, "")), text: inline(fileText) });
    } else if (note !== undefined) {
      blocks.push({ type: "note", text: inline(note) });
    } else if (tag === "h3") {
      blocks.push({ type: "heading", text: inline(body) });
    } else if (tag === "p" && (attributes || "").includes("lead") === false) {
      blocks.push({ type: "paragraph", text: inline(body) });
    } else if (tag === "ul" || tag === "ol") {
      blocks.push({ type: "list", ordered: tag === "ol", items: [...body.matchAll(/<li>([\s\S]*?)<\/li>/g)].map((item) => inline(item[1])) });
    } else if (tag === "pre") {
      const language = (body.match(/class="language-(\w+)"/) || [])[1] || "";
      blocks.push({ type: "code", language: language === "plaintext" ? "" : language, code: unescapeHtml(body.replace(/<[^>]+>/g, "")) });
    } else if (tag === "table") {
      blocks.push({ type: "table", rows: tableRows(body) });
    }
  }

  return blocks;
}

function blockMarkdown(block) {
  if (block.type === "heading") {
    return "### " + block.text;
  }

  if (block.type === "note") {
    return "> " + block.text;
  }

  if (block.type === "list") {
    return block.items.map((item, index) => (block.ordered ? (index + 1) + ". " : "- ") + item).join("\n");
  }

  if (block.type === "code") {
    return "```" + block.language + "\n" + block.code + "\n```";
  }

  if (block.type === "table") {
    const lines = block.rows.map((cells) => "| " + cells.map((cell) => cell.replace(/\|/g, "\\|")).join(" | ") + " |");
    lines.splice(1, 0, "|" + block.rows[0].map(() => " --- ").join("|") + "|");
    return lines.join("\n");
  }

  if (block.type === "link") {
    return "- [" + block.title + "](" + block.url + "): " + block.text;
  }

  return block.text;
}

function documentSections(html) {
  const main = html.slice(html.indexOf("<main"), html.indexOf("</main>"));

  return [...main.matchAll(/<section id="([\w-]+)"[^>]*>([\s\S]*?)<\/section>/g)].map((section) => ({
    id: section[1],
    title: inline((section[2].match(/<h2>([\s\S]*?)<\/h2>/) || ["", ""])[1]),
    lead: inline((section[2].match(/<p class="lead">([\s\S]*?)<\/p>/) || ["", ""])[1]),
    blocks: sectionBlocks(section[2]),
  }));
}

function sectionMarkdown(section) {
  return ["## " + section.title, section.lead, ...section.blocks.map(blockMarkdown)].join("\n\n");
}

function sourceFiles(folder) {
  return readdirSync(folder, { withFileTypes: true }).flatMap((entry) => {
    const path = join(folder, entry.name);
    return entry.isDirectory() ? sourceFiles(path) : entry.name.endsWith(".cs") ? [path] : [];
  });
}

function declaration(source, kind, name) {
  const start = source.search(new RegExp("public (?:readonly )?" + kind + " " + name + "\\b"));

  if (start < 0) {
    return null;
  }

  const lines = source.slice(start).split("\n");
  const end = lines.findIndex((line) => line === "    }");
  return lines.slice(0, end + 1).map((line) => line.replace(/^    /, "")).join("\n");
}

function apiReference() {
  const files = sourceFiles(join(packageRoot, "Runtime"));
  const sources = files.map((path) => readFileSync(path, "utf8"));
  const parts = [];
  const facade = readFileSync(join(packageRoot, "Runtime", "Facade", "EloraSDK.cs"), "utf8");
  const facadeMembers = facade.split("\n").filter((line) => /^\s+public (static|const)/.test(line) && line.includes(" class ") === false).map((line) => "    " + line.trim().replace(/\s*=>.*$/, ";").replace(/\)\s*$/, ");"));
  parts.push("```csharp\npublic static class EloraSDK\n{\n" + facadeMembers.join("\n") + "\n}\n```");

  const interfaces = [];
  const moduleSources = sourceFiles(join(packageRoot, "Runtime", "Modules")).map((path) => readFileSync(path, "utf8"));

  for (const source of moduleSources) {
    for (const match of source.matchAll(/public interface (I\w+)/g)) {
      interfaces.push({ name: match[1], text: declaration(source, "interface", match[1]) });
    }
  }

  interfaces.sort((left, right) => left.name.localeCompare(right.name));
  parts.push(...interfaces.map((entry) => "```csharp\n" + entry.text + "\n```"));

  for (const name of referenceTypes) {
    const source = sources.find((text) => new RegExp("public enum " + name + "\\b").test(text));

    if (source) {
      parts.push("```csharp\n" + declaration(source, "enum", name) + "\n```");
    }
  }

  for (const name of referenceStructs) {
    const source = sources.find((text) => new RegExp("public readonly struct " + name + "\\b").test(text));

    if (source) {
      const members = source.split("\n").filter((line) => /^\s+public [\w<>?,\s]+ \w+ \{ get; \}/.test(line)).map((line) => "    " + line.trim());
      parts.push("```csharp\npublic readonly struct " + name + "\n{\n" + members.join("\n") + "\n}\n```");
    }
  }

  return parts.join("\n\n");
}

function header() {
  return [
    "# Elora SDK",
    "",
    "Unity-пакет: одна WebGL-игра для Yandex Games, YouTube Playables, CrazyGames, Poki, GameDistribution, Y8, Lagged, MSN, Xiaomi, Facebook Instant Games, Playgama и Telegram через один API.",
    "",
    "Установка через Unity Package Manager по git-ссылке: " + installUrl,
    "Репозиторий: " + repository,
    "Документация: " + siteUrl,
    "Версия: " + version,
    "Обновлено: " + updated,
  ];
}

function rules() {
  return readFileSync(join(siteFolder, "llms-rules.md"), "utf8").trim();
}

function shortContext(sections) {
  return [
    ...header(),
    "",
    "Полный текст документации: " + siteUrl + "llms-full.txt",
    "Структурированный JSON: " + siteUrl + "docs.json",
    "",
    rules(),
    "",
    "## Разделы документации",
    "",
    sections.filter((section) => section.id !== "ai").map((section) => "- [" + section.title + "](" + siteUrl + "#" + section.id + "): " + section.lead).join("\n"),
    ""
  ].join("\n");
}

function fullContext(sections) {
  return [
    ...header(),
    "",
    rules(),
    "",
    sections.filter((section) => section.id !== "ai").map(sectionMarkdown).join("\n\n"),
    "",
    "## Справочник API",
    "",
    "Публичный API Elora SDK " + version + ", взят из исходного кода пакета.",
    "",
    apiReference(),
    ""
  ].join("\n").replace(/\n{3,}/g, "\n\n");
}

function structured(sections) {
  return JSON.stringify({
    name: "Elora SDK",
    version,
    updatedAt: updated,
    repository,
    installUrl,
    documentation: siteUrl,
    files: ["llms.txt", "llms-full.txt", "docs.json"].map((file) => siteUrl + file),
    sections: sections.filter((section) => section.id !== "ai"),
  }, null, 2) + "\n";
}

let html = readFileSync(join(siteFolder, "template.html"), "utf8");
html = html.replace(/\{\{EXAMPLE (\w+)\}\}/g, (match, name) => example(name));
html = html.replace(/\{\{IMAGE ([^}]+)\}\}/g, (match, path) => image(path));
html = html.replace(/\{\{VERSION\}\}/g, version);

const leftover = html.match(/\{\{[^}]+\}\}/);

if (leftover) {
  throw new Error("Unresolved placeholder " + leftover[0]);
}

const sections = documentSections(html);
const files = {
  "llms.txt": shortContext(sections),
  "llms-full.txt": fullContext(sections),
  "docs.json": structured(sections),
};
const outIndex = process.argv.indexOf("--out");

if (outIndex >= 0) {
  const outFolder = process.argv[outIndex + 1];
  mkdirSync(outFolder, { recursive: true });
  writeFileSync(join(outFolder, "index.html"), "<!doctype html>\n<html lang=\"ru\">\n<head>\n<meta charset=\"utf-8\">\n<meta name=\"viewport\" content=\"width=device-width,initial-scale=1,viewport-fit=cover\">\n</head>\n<body>\n" + html + "\n</body>\n</html>\n");
  Object.entries(files).forEach(([name, text]) => writeFileSync(join(outFolder, name), text));
  console.log("Built " + outFolder + " for " + version);
} else {
  writeFileSync(join(siteFolder, "index.html"), html);
  Object.entries(files).forEach(([name, text]) => writeFileSync(join(siteFolder, name), text));
  console.log("Built index.html, llms.txt, llms-full.txt and docs.json for " + version);
}
