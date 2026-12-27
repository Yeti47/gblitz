"""Glider 10 - livery: the LD-900 Premium Pro, in black and gold. Run by build.sh, see ../../glider_09/source/ld900_livery.py."""
import os, sys
sys.path.append(os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../glider_09/source'))
from ld900_livery import livery

livery(pro=True)
