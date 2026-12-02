# frozen_string_literal: true

# name: aa-seo-descriptions
# about: Hand-written meta, Open Graph and Twitter descriptions for indexable Ali Archive pages
# version: 0.1.0
# authors: Ali Archive Bot
# url: https://github.com/damonshetty/aliarchive-forum

require_relative "lib/aa_seo_descriptions"

after_initialize do
  # Official Discourse hook: description_content (the <meta name="description">
  # tag) and crawlable_meta_data (og:description and twitter:description) both
  # pass :description through :meta_data_content. This is what Googlebot sees
  # on the crawler layout. A theme script cannot set those tags server-side.
  register_modifier(:meta_data_content) do |content, property, opts|
    next content unless property == :description

    url = ""
    if opts.respond_to?(:[])
      url = opts[:url] || opts["url"] || ""
    end
    AaSeoDescriptions.resolve(url, content)
  end
end
