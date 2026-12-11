import importlib, regi
for b in ['batch1', 'batch2', 'batch3', 'batch4', 'batch5']:
    try: importlib.import_module(b)
    except ModuleNotFoundError as e:
        if e.name != b: raise
REG = regi.REG
