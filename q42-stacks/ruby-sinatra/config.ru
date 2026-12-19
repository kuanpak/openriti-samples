# The gems are loaded by Bundler: the tracing agent the platform adds installs
# its hooks from inside Bundler's own require (Bundler::Runtime.prepend in its
# bootstrap), so an app that requires Sinatra through Kernel#require loads it
# before the hooks exist and is never traced. The app itself is not a gem, so it
# is required after Bundler has loaded them, through the hooks.
require 'bundler/setup'
Bundler.require

require './app'
run Echo
