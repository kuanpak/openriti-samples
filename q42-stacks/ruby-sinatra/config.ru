# The gems are loaded by Bundler, not by require './app' alone: the tracing
# agent the platform adds installs its hooks from inside Bundler's own require
# (Bundler::Runtime.prepend in its bootstrap), so an app that requires Sinatra
# through Kernel#require loads it before the hooks exist and is never traced.
# Bundler.setup is the idiom a Bundler-managed Rack app uses in any case.
require 'bundler/setup'
Bundler.require

run Echo
