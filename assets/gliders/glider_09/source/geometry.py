"""Glider 09 - geometry: the LD-900. One smooth body, one camera, two engines that look like earbuds, and a cable for each. See ld900.py."""
from ld900 import *

GLASS = (.004, .005, .007, 1)                       # black, like a screen that is switched off
SOCKETS = sockets(pro=False)
build = lambda: assemble(pro=False)
