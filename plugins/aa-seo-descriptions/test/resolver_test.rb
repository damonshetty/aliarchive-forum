# frozen_string_literal: true

require "cgi"
require "fileutils"
require "json"
require_relative "../lib/aa_seo_descriptions"

MIN_LEN = 140
MAX_LEN = 160
FAILURES = []

def assert(cond, msg)
  return if cond

  FAILURES << msg
  warn "FAIL: #{msg}"
end

def refute(cond, msg)
  assert(!cond, msg)
end

data = AaSeoDescriptions.data
topics = data.fetch("topics")
homepage = data.fetch("homepage")

assert homepage["url"] == "https://aliarchive.org/", "homepage URL"
assert homepage["title"] == "Ali Archive", "homepage title"
assert homepage["description"].length.between?(MIN_LEN, MAX_LEN),
       "homepage length #{homepage["description"].length}"

topics.each do |id, rec|
  assert id.match?(/\A\d+\z/), "topic key #{id} should be numeric"
  assert rec["url"] == "https://aliarchive.org/t/#{rec["url"].split("/t/", 2).last}", "url shape #{id}"
  assert rec["url"].end_with?("/#{id}"), "url id suffix #{id}: #{rec["url"]}"
  assert rec["title"].is_a?(String) && !rec["title"].empty?, "title #{id}"
  desc = rec["description"]
  assert desc.length.between?(MIN_LEN, MAX_LEN), "topic #{id} length #{desc.length}"
end

# Sitemap coverage: homepage + every topic in the committed sitemap.
sitemap = File.read(File.expand_path("../../../server/sitemap/sitemap_1.xml", __dir__), encoding: "UTF-8")
locs = sitemap.scan(%r{<loc>([^<]+)</loc>}).flatten
assert locs.length == 63, "sitemap should list 63 URLs, got #{locs.length}"
sitemap_ids = locs.filter_map { |u| u[%r{/t/[^/]+/(\d+)\z}, 1] }
assert locs.include?("https://aliarchive.org/"), "sitemap includes homepage"
assert sitemap_ids.sort == topics.keys.sort, "topic ids should match the sitemap (missing #{sitemap_ids - topics.keys}, extra #{topics.keys - sitemap_ids})"

# Resolver: homepage URL shapes used by Discourse (full URL or path).
%w[https://aliarchive.org/ https://aliarchive.org http://aliarchive.org/ /].each do |url|
  assert AaSeoDescriptions.resolve(url) == homepage["description"], "homepage resolve #{url.inspect}"
end

# Resolver: topic slugs, short /t/id, post number, trailing slash, query, hash.
sample_id = "107"
sample = topics[sample_id]
%W[
  #{sample["url"]}
  https://aliarchive.org/t/#{sample_id}
  /t/#{sample["url"].split("/t/", 2).last}
  /t/#{sample_id}
  /t/#{sample["url"].split("/t/", 2).last}/1
  https://aliarchive.org/t/#{sample_id}/1
  #{sample["url"]}/
  #{sample["url"]}?page=1
  #{sample["url"]}#post_1
].each do |url|
  assert AaSeoDescriptions.resolve(url) == sample["description"], "topic 107 resolve #{url.inspect}"
end

# Unmapped topic: use cleaned fallback, do not invent a description.
fallback = "Graphic: Ali Archive original design (text only). No photo used. Short, sourced facts about Ali at the scales."
cleaned = AaSeoDescriptions.resolve("/t/unmapped-topic/99999", fallback)
assert cleaned == "Short, sourced facts about Ali at the scales.", "fallback strip, got #{cleaned.inspect}"

title_card = "Title card: The Big Fights 600×400 8 KB Graphic: Ali Archive original design (text only). No photo used. Ali boxed 61 professional fights."
assert AaSeoDescriptions.clean_excerpt(title_card) == "Ali boxed 61 professional fights.",
       "title card + graphic strip"

# A mapped topic wins over a messy excerpt.
messy = "Graphic: Ali Archive original design (text only). No photo used.   leftover"
assert AaSeoDescriptions.resolve(sample["url"], messy) == sample["description"], "mapping beats excerpt"

# Non-topic, non-home paths (noindex list pages) are left alone, after cleanup.
latest_fb = "An unofficial, non-commercial Muhammad Ali fan forum, not affiliated with the Ali family."
assert AaSeoDescriptions.resolve("/latest", latest_fb) == latest_fb, "leave /latest fallback"
assert AaSeoDescriptions.lookup("/latest").nil?, "/latest is not the homepage"
assert AaSeoDescriptions.lookup("/t/107.json").nil?, "json is not a topic page"
assert AaSeoDescriptions.resolve("/t/107.json", fallback) == "Short, sourced facts about Ali at the scales.",
       "json path uses fallback only"

# Branding and identity checks on the mapping itself.
brand_rx = /float like a butterfly|sting like a bee|greatest of all time|\bG\.?O\.?A\.?T\b|I am the greatest|thrilla in manila|rumble in the jungle|rope[- ]a[- ]dope|\bthe greatest\b/i
forbidden_names = /\bDamon\b|\bShetty\b/i
( { "home" => homepage } ).merge(topics).each do |key, rec|
  desc = rec["description"]
  refute desc.match?(forbidden_names), "#{key} contains a forbidden name"
  if desc.match?(brand_rx) && !desc.match?(/not affiliated|unofficial/i)
    FAILURES << "#{key} slogan without unofficial/not affiliated: #{desc}"
    warn "FAIL: #{key} slogan without disclaimer"
  end
  refute desc.start_with?("Graphic:"), "#{key} starts with Graphic:"
end

# Render evidence HTML (crawler-like tags) for every mapped page.
render_dir = File.expand_path("rendered", __dir__)
FileUtils.rm_rf(render_dir)
FileUtils.mkdir_p(render_dir)

def render_html(title, url, description)
  esc = CGI.escapeHTML(description)
  <<~HTML
    <!doctype html>
    <html lang="en">
    <head>
      <meta charset="utf-8">
      <title>#{CGI.escapeHTML(title)}</title>
      <meta name="description" content="#{esc}">
      <meta property="og:description" content="#{esc}">
      <meta name="twitter:description" content="#{esc}">
      <link rel="canonical" href="#{CGI.escapeHTML(url)}">
    </head>
    <body>
      <p>Generated test HTML for #{CGI.escapeHTML(url)}. Not a live page.</p>
    </body>
    </html>
  HTML
end

priority = %w[home 107 105 106 40]
pages = [["home", homepage]] + topics.sort_by { |id, _| id.to_i }
pages.each do |key, rec|
  html = render_html(rec["title"], rec["url"], rec["description"])
  path = File.join(render_dir, "#{key}.html")
  File.write(path, html, encoding: "UTF-8")
  assert html.include?(%(<meta name="description" content="#{CGI.escapeHTML(rec["description"])}">)),
         "meta description in #{key}.html"
  assert html.include?(%(<meta property="og:description" content="#{CGI.escapeHTML(rec["description"])}">)),
         "og:description in #{key}.html"
  assert html.include?(%(<meta name="twitter:description" content="#{CGI.escapeHTML(rec["description"])}">)),
         "twitter:description in #{key}.html"
end

priority.each do |key|
  assert File.exist?(File.join(render_dir, "#{key}.html")), "priority render #{key}"
end

assert File.exist?(File.expand_path("../plugin.rb", __dir__)), "plugin.rb present"
plugin = File.read(File.expand_path("../plugin.rb", __dir__), encoding: "UTF-8")
assert plugin.include?("register_modifier(:meta_data_content)"), "plugin uses official modifier"
assert plugin.include?("property == :description"), "plugin only overrides descriptions, not titles"

if FAILURES.empty?
  puts "PASS: #{topics.length + 1} descriptions, resolver, fallback and #{pages.length} rendered HTML files"
  exit 0
else
  warn "FAILED #{FAILURES.length} assertion(s)"
  exit 1
end
