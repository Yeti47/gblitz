"""Glider 10 - geometry: the LD-900 Premium Pro. The LD-900 with a third engine, bigger fins, nine cameras, and no cables. See ../../glider_09/source/ld900.py."""
import os, sys
sys.path.append(os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../glider_09/source'))
from ld900 import *

GLASS = (.030, .018, .004, 1)                       # black with a trace of gold
SOCKETS = sockets(pro=True)
build = lambda: assemble(pro=True)
