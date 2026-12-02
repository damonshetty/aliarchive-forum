# frozen_string_literal: true

require "json"

# Resolves a hand-written search description for an Ali Archive URL.
# Pure Ruby: no Discourse dependency, so tests can run without the forum.
module AaSeoDescriptions
  DATA_PATH = File.expand_path("../data/descriptions.json", __dir__)

  GRAPHIC_LINE = /
    Graphic:\s*Ali[ ]Archive[ ]original[ ]design[ ]\(text[ ]only\)\.\s*No[ ]photo[ ]used\.
  /ix

  class << self
    def data
      @data ||= JSON.parse(File.read(DATA_PATH, encoding: "UTF-8"))
    end

    def reset!
      @data = nil
    end

    def normalize_path(url)
      path = url.to_s.strip
      path = path.sub(%r{\Ahttps?://[^/]+}i, "")
      path = path.split("?", 2).first.to_s.split("#", 2).first.to_s
      path = "/" if path.empty?
      path
    end

    def homepage?(url)
      normalize_path(url) == "/"
    end

    # Discourse topic paths are /t/{id}, /t/{id}/{post}, /t/{slug}/{id},
    # or /t/{slug}/{id}/{post}. A leading numeric segment is the id, not a slug.
    def topic_id_from_url(url)
      path = normalize_path(url).delete_suffix("/")
      parts = path.split("/")
      return nil unless parts[0] == "" && parts[1] == "t" && parts.length >= 3

      if parts[2].match?(/\A\d+\z/)
        return parts[2] if parts.length == 3 || (parts.length == 4 && parts[3].match?(/\A\d+\z/))

        return nil
      end

      if parts.length >= 4 && parts[3].match?(/\A\d+\z/)
        return parts[3] if parts.length == 4 || (parts.length == 5 && parts[4].match?(/\A\d+\z/))
      end

      nil
    end

    def lookup(url)
      if homepage?(url)
        return data.dig("homepage", "description")
      end

      id = topic_id_from_url(url)
      return nil unless id

      data.dig("topics", id, "description")
    end

    def clean_excerpt(text)
      return text if text.nil? || text.to_s.empty?

      cleaned = text.to_s
      # Drop a leading title-card line so the Graphic credit is at the start.
      cleaned = cleaned.sub(/\ATitle card:.*?#{GRAPHIC_LINE}/im) { "Graphic: Ali Archive original design (text only). No photo used." }
      cleaned = cleaned.sub(/\A(?:#{GRAPHIC_LINE}\s*)+/i, "")
      cleaned.gsub(/[ \t]+/, " ").gsub(/\n+/, " ").strip
    end

    # Prefer a hand-written description; otherwise return a cleaned fallback
    # (Discourse's auto excerpt) so a "Graphic:" credit line is not shown.
    def resolve(url, fallback_content = nil)
      lookup(url) || clean_excerpt(fallback_content)
    end
  end
end
